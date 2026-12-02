
using System.Text.RegularExpressions;
using backend.DTOs.Warehouses;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class WarehouseService : IWarehouseService
{
    private readonly IWarehouseRepository _warehouseRepository;

    public WarehouseService(
        IWarehouseRepository warehouseRepository)
    {
        _warehouseRepository = warehouseRepository;
    }

    public async Task<IReadOnlyList<WarehouseResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var warehouses = await _warehouseRepository.GetAllAsync(
            cancellationToken);

        return warehouses
            .Select(warehouse => MapToResponse(
                warehouse,
                warehouse.OwnerBranch))
            .ToList();
    }

    public async Task<WarehouseResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "Warehouse ID must be greater than zero.",
                nameof(id));
        }

        var warehouse = await _warehouseRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (warehouse is null)
        {
            throw new WarehouseNotFoundException(id);
        }

        return MapToResponse(
            warehouse,
            warehouse.OwnerBranch);
    }

    public async Task<WarehouseResponseDto> CreateAsync(
        CreateWarehouseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedCode = NormalizeCode(request.Code);
        var normalizedName = NormalizeName(request.Name);
        var normalizedType = NormalizeWarehouseType(
            request.WarehouseType);
        var normalizedAddress = NormalizeAddress(request.Address);

        ValidateInput(
            normalizedCode,
            normalizedName,
            normalizedType,
            request.OwnerBranchId);

        await using var transaction =
            await _warehouseRepository.BeginTransactionAsync(
                cancellationToken);

        Branch? ownerBranch = null;

        if (request.OwnerBranchId.HasValue)
        {
            var ownerBranchId = request.OwnerBranchId.Value;

            var locked = await _warehouseRepository
                .LockBranchForUpdateAsync(
                    ownerBranchId,
                    cancellationToken);

            if (!locked)
            {
                throw new BranchNotFoundException(ownerBranchId);
            }

            ownerBranch = await _warehouseRepository.GetBranchByIdAsync(
                ownerBranchId,
                cancellationToken);

            if (ownerBranch is null)
            {
                throw new BranchNotFoundException(ownerBranchId);
            }

            if (!ownerBranch.IsActive)
            {
                throw new InactiveBranchCannotOwnWarehouseException();
            }
        }

        var codeExists = await _warehouseRepository.ExistsByCodeAsync(
            normalizedCode,
            cancellationToken: cancellationToken);

        if (codeExists)
        {
            throw new WarehouseCodeAlreadyExistsException();
        }

        var warehouse = new Warehouse
        {
            Code = normalizedCode,
            Name = normalizedName,
            WarehouseType = normalizedType,
            OwnerBranchId = request.OwnerBranchId,
            OwnerBranch = ownerBranch,
            Address = normalizedAddress,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _warehouseRepository.AddAsync(
            warehouse,
            cancellationToken);

        await _warehouseRepository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToResponse(
            warehouse,
            ownerBranch);
    }

    public async Task<WarehouseResponseDto> UpdateAsync(
        int id,
        UpdateWarehouseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (id <= 0)
        {
            throw new ArgumentException(
                "Warehouse ID must be greater than zero.",
                nameof(id));
        }

        var normalizedCode = NormalizeCode(request.Code);
        var normalizedName = NormalizeName(request.Name);
        var normalizedType = NormalizeWarehouseType(
            request.WarehouseType);
        var normalizedAddress = NormalizeAddress(request.Address);

        ValidateInput(
            normalizedCode,
            normalizedName,
            normalizedType,
            request.OwnerBranchId);

        await using var transaction =
            await _warehouseRepository.BeginTransactionAsync(
                cancellationToken);

        // Read the current owner so we can determine
        // which branch rows must be locked first.
        var warehouse = await _warehouseRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (warehouse is null)
        {
            throw new WarehouseNotFoundException(id);
        }

        var branchIdsToLock = new SortedSet<int>();

        if (warehouse.OwnerBranchId.HasValue)
        {
            branchIdsToLock.Add(warehouse.OwnerBranchId.Value);
        }

        if (request.OwnerBranchId.HasValue)
        {
            branchIdsToLock.Add(request.OwnerBranchId.Value);
        }

        // Always lock Branch rows before Warehouse.
        foreach (var branchId in branchIdsToLock)
        {
            var branchLocked =
                await _warehouseRepository.LockBranchForUpdateAsync(
                    branchId,
                    cancellationToken);

            if (!branchLocked)
            {
                throw new BranchNotFoundException(branchId);
            }
        }

        var warehouseLocked =
            await _warehouseRepository.LockWarehouseForUpdateAsync(
                id,
                cancellationToken);

        if (!warehouseLocked)
        {
            throw new WarehouseNotFoundException(id);
        }

        await _warehouseRepository.ReloadAsync(
            warehouse,
            cancellationToken);

        // Fail safely if ownership changed while we were
        // acquiring the locks.
        if (warehouse.OwnerBranchId.HasValue &&
            !branchIdsToLock.Contains(warehouse.OwnerBranchId.Value))
        {
            throw new InvalidOperationException(
                "Warehouse ownership changed during the update. Please retry.");
        }

        if (!warehouse.IsActive)
        {
            throw new InactiveWarehouseCannotBeUpdatedException();
        }

        Branch? ownerBranch = null;

        if (request.OwnerBranchId.HasValue)
        {
            var ownerBranchId = request.OwnerBranchId.Value;

            ownerBranch = await _warehouseRepository.GetBranchByIdAsync(
                ownerBranchId,
                cancellationToken);

            if (ownerBranch is null)
            {
                throw new BranchNotFoundException(ownerBranchId);
            }

            if (!ownerBranch.IsActive)
            {
                throw new InactiveBranchCannotOwnWarehouseException();
            }
        }

        var codeExists = await _warehouseRepository.ExistsByCodeAsync(
            normalizedCode,
            excludeWarehouseId: id,
            cancellationToken: cancellationToken);

        if (codeExists)
        {
            throw new WarehouseCodeAlreadyExistsException();
        }

        warehouse.Code = normalizedCode;
        warehouse.Name = normalizedName;
        warehouse.WarehouseType = normalizedType;
        warehouse.OwnerBranchId = request.OwnerBranchId;
        warehouse.OwnerBranch = ownerBranch;
        warehouse.Address = normalizedAddress;
        warehouse.UpdatedAtUtc = DateTime.UtcNow;

        await _warehouseRepository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToResponse(
            warehouse,
            ownerBranch);
    }

    public async Task DeactivateAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
                "Warehouse ID must be greater than zero.",
                nameof(id));
        }

        await using var transaction =
            await _warehouseRepository.BeginTransactionAsync(
                cancellationToken);

        // Initial read to determine the owner branch.
        var warehouse = await _warehouseRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (warehouse is null)
        {
            throw new WarehouseNotFoundException(id);
        }

        var initialOwnerBranchId = warehouse.OwnerBranchId;

        // Lock Branch first to keep the same lock order
        // used by other warehouse-related services.
        if (initialOwnerBranchId.HasValue)
        {
            var branchLocked =
                await _warehouseRepository.LockBranchForUpdateAsync(
                    initialOwnerBranchId.Value,
                    cancellationToken);

            if (!branchLocked)
            {
                throw new BranchNotFoundException(
                    initialOwnerBranchId.Value);
            }
        }

        var warehouseLocked =
            await _warehouseRepository.LockWarehouseForUpdateAsync(
                id,
                cancellationToken);

        if (!warehouseLocked)
        {
            throw new WarehouseNotFoundException(id);
        }

        await _warehouseRepository.ReloadAsync(
            warehouse,
            cancellationToken);

        // If ownership changed before the lock was acquired,
        // do not continue with an incomplete lock set.
        if (warehouse.OwnerBranchId != initialOwnerBranchId)
        {
            throw new InvalidOperationException(
                "Warehouse ownership changed during deactivation. Please retry.");
        }

        // Idempotent deactivation.
        if (!warehouse.IsActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var hasActiveDependencies =
            await _warehouseRepository.HasActiveDependenciesAsync(
                id,
                cancellationToken);

        if (hasActiveDependencies)
        {
            throw new WarehouseHasActiveDependenciesException();
        }

        warehouse.IsActive = false;
        warehouse.UpdatedAtUtc = DateTime.UtcNow;

        await _warehouseRepository.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static string NormalizeCode(string? code)
    {
        return (code ?? string.Empty)
            .Trim()
            .ToUpperInvariant();
    }

    private static string NormalizeName(string? name)
    {
        return (name ?? string.Empty).Trim();
    }

    private static string NormalizeWarehouseType(string? type)
    {
        return (type ?? string.Empty)
            .Trim()
            .ToUpperInvariant();
    }

    private static string? NormalizeAddress(string? address)
    {
        var normalized = address?.Trim();

        return string.IsNullOrWhiteSpace(normalized)
            ? null
            : normalized;
    }

    private static void ValidateInput(
        string code,
        string name,
        string warehouseType,
        int? ownerBranchId)
    {
        if (code.Length is < 2 or > 30)
        {
            throw new ArgumentException(
                "Warehouse code must contain between 2 and 30 characters.");
        }

        if (!Regex.IsMatch(
            code,
            @"^[A-Z0-9][A-Z0-9_-]*$"))
        {
            throw new ArgumentException(
                "Warehouse code contains invalid characters.");
        }

        if (name.Length is < 2 or > 150)
        {
            throw new ArgumentException(
                "Warehouse name must contain between 2 and 150 characters.");
        }

        if (warehouseType.Length > 20 ||
            !WarehouseBusinessRules.IsValidWarehouseType(warehouseType))
        {
            throw new ArgumentException(
                "Warehouse type must be CENTRAL, BRANCH, or REGIONAL.");
        }

        if (ownerBranchId.HasValue && ownerBranchId.Value <= 0)
        {
            throw new ArgumentException(
                "Owner branch ID must be greater than zero.");
        }

        if (!WarehouseBusinessRules.IsValidOwnership(
            warehouseType,
            ownerBranchId))
        {
            throw new ArgumentException(
                "Invalid warehouse ownership for the selected warehouse type.");
        }
    }

    private static WarehouseResponseDto MapToResponse(
        Warehouse warehouse,
        Branch? ownerBranch)
    {
        return new WarehouseResponseDto
        {
            Id = warehouse.Id,
            Code = warehouse.Code,
            Name = warehouse.Name,
            WarehouseType = warehouse.WarehouseType,
            OwnerBranchId = warehouse.OwnerBranchId,
            OwnerBranchCode = ownerBranch?.Code,
            OwnerBranchName = ownerBranch?.Name,
            Address = warehouse.Address,
            IsActive = warehouse.IsActive,
            CreatedAtUtc = warehouse.CreatedAtUtc,
            UpdatedAtUtc = warehouse.UpdatedAtUtc
        };
    }
}
