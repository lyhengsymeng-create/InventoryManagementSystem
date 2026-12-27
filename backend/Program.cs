
using backend.Data;
using backend.Exceptions;
using backend.Repositories;
using backend.Repositories.Interfaces;
using backend.Services;
using backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using backend.Models;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using backend.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"));

    // Log SQL queries only in Development environment.
    if (builder.Environment.IsDevelopment())
    {
        options.LogTo(
            Console.WriteLine,
            LogLevel.Information);
    }
});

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

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IBranchRepository, BranchRepository>();
builder.Services.AddScoped<IUserBranchAssignmentRepository,
    UserBranchAssignmentRepository>();
builder.Services.AddScoped<IUserBranchAssignmentService,
    UserBranchAssignmentService>();
builder.Services.AddScoped<IBranchService, BranchService>();
builder.Services.AddScoped<IWarehouseBranchAssignmentRepository,
    WarehouseBranchAssignmentRepository>();
builder.Services.AddScoped<IWarehouseBranchAssignmentService,
    WarehouseBranchAssignmentService>();
builder.Services.AddScoped<IWarehouseRepository, WarehouseRepository>();
builder.Services.AddScoped<IWarehouseService, WarehouseService>();
builder.Services.AddScoped<IStockMovementRepository,
    StockMovementRepository>();

builder.Services.AddScoped<IStockMovementReferenceNumberGenerator,
    StockMovementReferenceNumberGenerator>();

builder.Services.AddScoped<IStockMovementService,
    StockMovementService>();

builder.Services.AddScoped<IStockReservationRepository,
    StockReservationRepository>();

builder.Services.AddScoped<IStockReservationReferenceNumberGenerator,
    StockReservationReferenceNumberGenerator>();

builder.Services.AddScoped<IStockReservationService,
    StockReservationService>();

builder.Services.AddScoped<IStockReconciliationRepository,
    StockReconciliationRepository>();

builder.Services.AddScoped<IStockReconciliationReferenceNumberGenerator,
    StockReconciliationReferenceNumberGenerator>();

builder.Services.AddScoped<IStockMovementPostingService,
    StockMovementPostingService>();
builder.Services.AddScoped<IStockReconciliationService,
    StockReconciliationService>();


builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
// JWT Options Validation
builder.Services.AddSingleton<
    IValidateOptions<JwtOptions>,
    JwtOptionsValidator>();

builder.Services
    .AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .ValidateOnStart();

// JWT Authentication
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


builder.Services.AddAuthorization(options =>
{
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

public partial class Program
{
}
