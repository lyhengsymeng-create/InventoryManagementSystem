
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace backend.Exceptions;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ProductNotFoundException ex =>
                (404, "Product Not Found", ex.Message),

            BranchNotFoundException ex =>
                (404, "Branch Not Found", ex.Message),
            UserNotFoundException ex =>
                (404, "User Not Found", ex.Message),

            WarehouseNotFoundException ex =>
                (404, "Warehouse Not Found", ex.Message),

            StockMovementNotFoundException ex =>
                (404, "Stock Movement Not Found", ex.Message),

            WarehouseBranchAssignmentNotFoundException ex =>
                (404, "Assignment Not Found", ex.Message),

            UserBranchAssignmentNotFoundException ex =>
                (404, "User Branch Assignment Not Found", ex.Message),

            UserWarehouseAssignmentNotFoundException ex =>
                (404, "User Warehouse Assignment Not Found", ex.Message),

            StockReservationNotFoundException ex =>
                (404, "Stock Reservation Not Found", ex.Message),

            StockReconciliationNotFoundException ex =>
                (404, "Stock Reconciliation Not Found", ex.Message),

            StockReconciliationItemNotFoundException ex =>
                (404, "Stock Reconciliation Item Not Found", ex.Message),

            DuplicateSkuException ex =>
                (409, "Duplicate Product SKU", ex.Message),

            DuplicateEmailException ex =>
                (409, "Duplicate Email", ex.Message),

            BranchCodeAlreadyExistsException ex =>
                (409, "Duplicate Branch Code", ex.Message),

            BranchHasActiveDependenciesException ex =>
                (409, "Branch Has Active Dependencies", ex.Message),

            WarehouseCodeAlreadyExistsException ex =>
                (409, "Duplicate Warehouse Code", ex.Message),

            WarehouseHasActiveDependenciesException ex =>
                (409, "Warehouse Has Active Dependencies", ex.Message),

            WarehouseBranchAssignmentAlreadyExistsException ex =>
                (409, "Duplicate Warehouse Branch Assignment", ex.Message),
            UserBranchAssignmentAlreadyExistsException ex =>
                (409, "Duplicate Active User Branch Assignment", ex.Message),

           UserWarehouseAssignmentAlreadyExistsException ex =>
                (409, "Duplicate Active User Warehouse Assignment", ex.Message),

            InactiveBranchCannotBeAssignedException ex =>
                (409, "Inactive Branch", ex.Message),
            InactiveUserCannotBeAssignedException ex =>
                (409, "Inactive User", ex.Message),

            InactiveBranchCannotBeUpdatedException ex =>
                (409, "Inactive Branch", ex.Message),

            InactiveBranchCannotOwnWarehouseException ex =>
                (409, "Inactive Branch", ex.Message),

            InactiveWarehouseCannotBeAssignedException ex =>
                (409, "Inactive Warehouse", ex.Message),

            InactiveWarehouseCannotBeUpdatedException ex =>
                (409, "Inactive Warehouse", ex.Message),

            InsufficientStockException ex =>
                (409, "Insufficient Stock", ex.Message),

            InvalidStockMovementStateException ex =>
                (409, "Invalid Stock Movement State", ex.Message),

            InvalidStockReconciliationStateException ex =>
                (409, "Invalid Stock Reconciliation State", ex.Message),

            StockMovementAlreadyReversedException ex =>
                (409, "Stock Movement Already Reversed", ex.Message),

            InvalidOperationException ex =>
                (409, "Operation Conflict", ex.Message),

            CategoryNotFoundException ex =>
                (400, "Invalid Category", ex.Message),

            InvalidRegistrationException ex =>
                (400, "Invalid Registration", ex.Message),

            ArgumentException ex =>
                (400, "Invalid Request", ex.Message),

            // 401 - Unauthorized
            InvalidCredentialsException ex =>
                (401, "Unauthorized", ex.Message),

            _ =>
                (500, "Internal Server Error",
                    "An unexpected error occurred.")
        };

        if (statusCode == 500)
        {
            
            _logger.LogError(
                exception,
                "An unexpected exception occurred.");
        }
        else
        {
            _logger.LogWarning(
                "Handled exception {ExceptionType}: {Message}",
                exception.GetType().Name,
                detail);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            cancellationToken);

        return true;
    }
}
