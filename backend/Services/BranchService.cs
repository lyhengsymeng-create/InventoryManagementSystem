using backend.DTOs.Branches;
using backend.Exceptions;
using backend.Models;
using backend.Repositories.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services;

public sealed class BranchService : IBranchService
{
    private readonly IBranchRepository _branchRepository;

    public BranchService(IBranchRepository branchRepository)
    {
        _branchRepository = branchRepository;
    }

    public async Task<IReadOnlyList<BranchResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var branches = await _branchRepository.GetAllAsync(
            cancellationToken);

        return branches.Select(MapToResponse).ToList();
    }

    public async Task<BranchResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
           "Branch ID must be greater than zero.");
        }

        var branch = await _branchRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (branch is null)
        {
            throw new BranchNotFoundException(id);
        }

        return MapToResponse(branch);
    }

    public async Task<BranchResponseDto> CreateAsync(
        CreateBranchRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedCode = NormalizeCode(request.Code);
        var normalizedName = NormalizeName(request.Name);
        var normalizedAddress = NormalizeAddress(request.Address);

        ValidateInput(normalizedCode, normalizedName);

        var codeExists = await _branchRepository.ExistsByCodeAsync(
            normalizedCode,
            cancellationToken: cancellationToken);

        if (codeExists)
        {
            throw new BranchCodeAlreadyExistsException();
        }

        var branch = new Branch
        {
            Code = normalizedCode,
            Name = normalizedName,
            Address = normalizedAddress,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _branchRepository.AddAsync(
            branch,
            cancellationToken);

        await _branchRepository.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(branch);
    }

    public async Task<BranchResponseDto> UpdateAsync(
        int id,
        UpdateBranchRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (id <= 0)
        {
            throw new ArgumentException(
            "Branch ID must be greater than zero.");
        }

        var branch = await _branchRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (branch is null)
        {
            throw new BranchNotFoundException(id);
        }

        if (!branch.IsActive)
        {
            throw new InactiveBranchCannotBeUpdatedException();
        }

        var normalizedCode = NormalizeCode(request.Code);
        var normalizedName = NormalizeName(request.Name);
        var normalizedAddress = NormalizeAddress(request.Address);

        ValidateInput(normalizedCode, normalizedName);

        var codeExists = await _branchRepository.ExistsByCodeAsync(
            normalizedCode,
            excludeBranchId: id,
            cancellationToken: cancellationToken);

        if (codeExists)
        {
            throw new BranchCodeAlreadyExistsException();
        }

        branch.Code = normalizedCode;
        branch.Name = normalizedName;
        branch.Address = normalizedAddress;
        branch.UpdatedAtUtc = DateTime.UtcNow;

        await _branchRepository.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(branch);
    }

    public async Task DeactivateAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentException(
            "Branch ID must be greater than zero.",
            nameof(id));
        }

        await using var transaction = await _branchRepository.BeginTransactionAsync(
           cancellationToken);
        var locked = await _branchRepository.LockBranchForUpdateAsync(
            id, cancellationToken);

        if (!locked)
        {
            throw new BranchNotFoundException(id);
        }
        var branch = await _branchRepository.GetByIdAsync(
            id, cancellationToken);

        if (branch is null )
        {
            throw new BranchNotFoundException(id);
        }
        if (!branch.IsActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return ; 
        }

        var hasActiveDependencies =
            await _branchRepository.HasActiveDependenciesAsync(
                id,
                cancellationToken);

        if (hasActiveDependencies)
        {
            throw new BranchHasActiveDependenciesException();
        }

        branch.IsActive = false;
        branch.UpdatedAtUtc = DateTime.UtcNow;

        await _branchRepository.SaveChangesAsync(
            cancellationToken);

        // Commit is required to persist the transaction.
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

    private static string? NormalizeAddress(string? address)
    {
        var normalized = address?.Trim();

        return string.IsNullOrWhiteSpace(normalized)
            ? null
            : normalized;
    }

    private static void ValidateInput(
        string code,
        string name)
    {
        if (code.Length is < 2 or > 30)
        {
            throw new ArgumentException(
                "Branch code must contain between 2 and 30 characters.");
        }

        if (name.Length is < 2 or > 150)
        {
            throw new ArgumentException(
                "Branch name must contain between 2 and 150 characters.");
        }
    }

    private static BranchResponseDto MapToResponse(Branch branch)
    {
        return new BranchResponseDto
        {
            Id = branch.Id,
            Code = branch.Code,
            Name = branch.Name,
            Address = branch.Address,
            IsActive = branch.IsActive,
            CreatedAtUtc = branch.CreatedAtUtc,
            UpdatedAtUtc = branch.UpdatedAtUtc
        };
    }
}