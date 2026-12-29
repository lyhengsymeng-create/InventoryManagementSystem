
using System.Security.Claims;
using backend.Data;
using backend.Exceptions;
using backend.Models;
using backend.Options;
using backend.Repositories;
using backend.Repositories.Interfaces;
using backend.Services;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// 1. APPLICATION SERVICES
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// 2. DATABASE CONFIGURATION
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"));

    // Log SQL queries only in Development.
    if (builder.Environment.IsDevelopment())
    {
        options.LogTo(
            Console.WriteLine,
            LogLevel.Information);
    }
});


// 3. CORS configuration with  frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// 4. DEPENDENCY INJECTION
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// -------------------- Branch --------------------
builder.Services.AddScoped<IBranchRepository, BranchRepository>();
builder.Services.AddScoped<IBranchService, BranchService>();

// -------------------- User Branch Assignment --------------------
builder.Services.AddScoped<IUserBranchAssignmentRepository,
    UserBranchAssignmentRepository>();

builder.Services.AddScoped<IUserBranchAssignmentService,
    UserBranchAssignmentService>();

// -------------------- Warehouse --------------------
builder.Services.AddScoped<IWarehouseRepository, WarehouseRepository>();
builder.Services.AddScoped<IWarehouseService, WarehouseService>();

// -------------------- Warehouse Branch Assignment --------------------
builder.Services.AddScoped<IWarehouseBranchAssignmentRepository,
    WarehouseBranchAssignmentRepository>();
builder.Services.AddScoped<IWarehouseBranchAssignmentService,
    WarehouseBranchAssignmentService>();

// -------------------- User Warehouse Assignment --------------------
builder.Services.AddScoped<IUserWarehouseAssignmentRepository,
    UserWarehouseAssignmentRepository>();

builder.Services.AddScoped<IUserWarehouseAssignmentService,
    UserWarehouseAssignmentService>();

// -------------------- Stock Movement --------------------

builder.Services.AddScoped<IStockMovementRepository,
    StockMovementRepository>();

builder.Services.AddScoped<
    IStockMovementReferenceNumberGenerator,
    StockMovementReferenceNumberGenerator>();

builder.Services.AddScoped<
    IStockMovementService,
    StockMovementService>();

builder.Services.AddScoped<
    IStockMovementPostingService,
    StockMovementPostingService>();

// -------------------- Stock Reservation --------------------
builder.Services.AddScoped<
    IStockReservationRepository,
    StockReservationRepository>();

builder.Services.AddScoped<
    IStockReservationReferenceNumberGenerator,
    StockReservationReferenceNumberGenerator>();

builder.Services.AddScoped<
    IStockReservationService,
    StockReservationService>();

// -------------------- Stock Reconciliation --------------------
builder.Services.AddScoped<
    IStockReconciliationRepository,
    StockReconciliationRepository>();

builder.Services.AddScoped<
    IStockReconciliationReferenceNumberGenerator,
    StockReconciliationReferenceNumberGenerator>();

builder.Services.AddScoped<
    IStockReconciliationService,
    StockReconciliationService>();

// 5. JWT OPTIONS CONFIGURATION
builder.Services.AddSingleton<
    IValidateOptions<JwtOptions>,
    JwtOptionsValidator>();

builder.Services
    .AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .ValidateOnStart();


// 6. AUTHENTICATION CONFIGURATION
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(
        JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>(
        (options, jwtOptionsAccessor) =>
        {
            var jwt = jwtOptionsAccessor.Value;

            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,

                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,

                    ValidateLifetime = true,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey =
                        new SymmetricSecurityKey(
                            Convert.FromBase64String(jwt.Key)),

                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role,

                    ClockSkew = TimeSpan.Zero
                };
        });


// 7. AUTHORIZATION POLICIES
builder.Services.AddAuthorization(options =>
{
    // -------------------- Stock Movements --------------------

    options.AddPolicy("StockMovements.Read", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockMovements.CreateDraft", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockMovements.UpdateDraft", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockMovements.CancelDraft", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockMovements.Post", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("MANAGER", "ADMIN");
    });

    options.AddPolicy("StockMovements.Reverse", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("MANAGER", "ADMIN");
    });

    // -------------------- Stock Reservations --------------------

    options.AddPolicy("StockReservations.Read", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockReservations.Create", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockReservations.Release", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    // -------------------- Stock Reconciliations --------------------

    options.AddPolicy("StockReconciliations.Read", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockReconciliations.CreateDraft", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockReconciliations.UpdateCount", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });

    options.AddPolicy("StockReconciliations.Post", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("MANAGER", "ADMIN");
    });

    options.AddPolicy("StockReconciliations.CancelDraft", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("STAFF", "MANAGER", "ADMIN");
    });
});

var app = builder.Build();

// 9. HTTP REQUEST PIPELINE   OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseCors("AngularClient");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

// Required for integration testing.
public partial class Program
{
}
