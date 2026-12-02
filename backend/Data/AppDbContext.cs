
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<WarehouseLocation> WarehouseLocations
        => Set<WarehouseLocation>();

    public DbSet<WarehouseBranchAssignment> WarehouseBranchAssignments
        => Set<WarehouseBranchAssignment>();

    public DbSet<InventoryBalance> InventoryBalances
        => Set<InventoryBalance>();




    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureProduct(modelBuilder);
        ConfigureCategory(modelBuilder);
        ConfigureUser(modelBuilder);

        ConfigureBranch(modelBuilder);
        ConfigureWarehouse(modelBuilder);
        ConfigureWarehouseLocation(modelBuilder);
        ConfigureWarehouseBranchAssignment(modelBuilder);
        ConfigureInventoryBalance(modelBuilder);

    }
    private static void ConfigureProduct(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint(
                    "CK_Products_Name_NotEmpty",
                    "length(trim(\"Name\")) > 0");

                table.HasCheckConstraint(
                    "CK_Products_SKU_NotEmpty",
                    "length(trim(\"SKU\")) > 0");

                table.HasCheckConstraint(
                    "CK_Products_UnitPrice_NonNegative",
                    "\"UnitPrice\" >= 0");

                table.HasCheckConstraint(
                    "CK_Products_Quantity_NonNegative",
                    "\"Quantity\" >= 0");
            });

            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureCategory(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>()
            .ToTable("categories");
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(u => u.Id);

            entity.Property(u => u.FullName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(u => u.PasswordHash)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(u => u.Role)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(u => u.IsActive)
                .IsRequired();

            entity.Property(u => u.CreatedAtUtc)
                .IsRequired();

            entity.Property(u => u.UpdatedAtUtc);
        });
    }

    private static void ConfigureBranch(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("Branches", table =>
            {
                table.HasCheckConstraint(
                    "CK_Branches_Code_NotEmpty",
                    "length(trim(\"Code\")) > 0");

                table.HasCheckConstraint(
                    "CK_Branches_Name_NotEmpty",
                    "length(trim(\"Name\")) > 0");
            });

            entity.HasKey(b => b.Id);

            entity.Property(b => b.Code)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(b => b.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(b => b.Address)
                .HasMaxLength(500);

            entity.Property(b => b.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(b => b.Code)
                .IsUnique()
                .HasDatabaseName("UX_Branches_Code");
        });
    }

    private static void ConfigureWarehouse(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("Warehouses", table =>
            {
                table.HasCheckConstraint(
                    "CK_Warehouses_Code_NotEmpty",
                    "length(trim(\"Code\")) > 0");

                table.HasCheckConstraint(
                    "CK_Warehouses_Name_NotEmpty",
                    "length(trim(\"Name\")) > 0");

                table.HasCheckConstraint(
                    "CK_Warehouses_Type_Valid",
                    "\"WarehouseType\" IN ('CENTRAL', 'BRANCH', 'REGIONAL')");

                table.HasCheckConstraint(
                    "CK_Warehouses_Ownership_Valid",
                    """
                    (
                        "WarehouseType" = 'CENTRAL'
                        AND "OwnerBranchId" IS NULL
                    )
                    OR
                    (
                        "WarehouseType" = 'BRANCH'
                        AND "OwnerBranchId" IS NOT NULL
                    )
                    OR
                    (
                        "WarehouseType" = 'REGIONAL'
                    )
                    """);
            });

            entity.HasKey(w => w.Id);

            entity.Property(w => w.Code)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(w => w.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(w => w.WarehouseType)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(w => w.Address)
                .HasMaxLength(500);

            entity.HasIndex(w => w.Code)
                .IsUnique()
                .HasDatabaseName("UX_Warehouses_Code");

            entity.HasOne(w => w.OwnerBranch)
                .WithMany(b => b.OwnedWarehouses)
                .HasForeignKey(w => w.OwnerBranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureWarehouseLocation(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WarehouseLocation>(entity =>
        {
            entity.ToTable("WarehouseLocations", table =>
            {
                table.HasCheckConstraint(
                    "CK_WarehouseLocations_Code_NotEmpty",
                    "length(trim(\"Code\")) > 0");

                table.HasCheckConstraint(
                    "CK_WarehouseLocations_Name_NotEmpty",
                    "length(trim(\"Name\")) > 0");

                table.HasCheckConstraint(
                    "CK_WarehouseLocations_Type_Valid",
                    """
                    "LocationType" IN (
                        'SELLABLE',
                        'DAMAGED',
                        'QUARANTINE'
                    )
                    """);
            });

            entity.HasKey(l => l.Id);

            entity.Property(l => l.Code)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(l => l.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(l => l.LocationType)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(l => new { l.WarehouseId, l.Code })
                .IsUnique()
                .HasDatabaseName("UX_WarehouseLocations_Warehouse_Code");

            entity.HasOne(l => l.Warehouse)
                .WithMany(w => w.Locations)
                .HasForeignKey(l => l.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureWarehouseBranchAssignment(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WarehouseBranchAssignment>(entity =>
        {
            entity.ToTable("WarehouseBranchAssignments", table =>
            {
                table.HasCheckConstraint(
                "CK_WarehouseBranchAssignments_Deactivation",
                """
                (
                    "IsActive" = TRUE
                    AND "DeactivatedAtUtc" IS NULL
                )
                OR
                (
                    "IsActive" = FALSE
                    AND "DeactivatedAtUtc" IS NOT NULL
                )
                """);

            });


            entity.HasKey(a => a.Id);

            entity.HasIndex(a => new { a.WarehouseId, a.BranchId })
                .HasDatabaseName("IX_WarehouseBranchAssignments_Warehouse_Branch");

            entity.HasIndex(a => new { a.WarehouseId, a.BranchId })
                .IsUnique()
                .HasFilter("\"IsActive\" = TRUE")
                .HasDatabaseName("UX_WarehouseBranchAssignments_Active");

            entity.HasIndex(a => a.BranchId)
                .HasDatabaseName("IX_WarehouseBranchAssignments_Branch");

            entity.HasOne(a => a.Warehouse)
                .WithMany(w => w.BranchAssignments)
                .HasForeignKey(a => a.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Branch)
                .WithMany(b => b.WarehouseAssignments)
                .HasForeignKey(a => a.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureInventoryBalance(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryBalance>(entity =>
        {
            entity.ToTable("InventoryBalances", table =>
            {
                table.HasCheckConstraint(
                    "CK_InventoryBalances_OnHand_NonNegative",
                    "\"QuantityOnHand\" >= 0");

                table.HasCheckConstraint(
                    "CK_InventoryBalances_Reserved_NonNegative",
                    "\"QuantityReserved\" >= 0");

                table.HasCheckConstraint(
                    "CK_InventoryBalances_Reserved_LTE_OnHand",
                    "\"QuantityReserved\" <= \"QuantityOnHand\"");
            });

            entity.HasKey(i => i.Id);

            entity.Property(i => i.QuantityOnHand)
                .HasPrecision(18, 3)
                .IsRequired();

            entity.Property(i => i.QuantityReserved)
                .HasPrecision(18, 3)
                .IsRequired();

            entity.Property(i => i.UpdatedAtUtc)
                .IsRequired();

            entity.HasIndex(i => new
            {
                i.ProductId,
                i.WarehouseLocationId
            })
                .IsUnique()
                .HasDatabaseName(
                    "UX_InventoryBalances_Product_Location");

            entity.HasIndex(i => i.WarehouseLocationId)
                .HasDatabaseName(
                    "IX_InventoryBalances_WarehouseLocation");

            entity.HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.WarehouseLocation)
                .WithMany(l => l.InventoryBalances)
                .HasForeignKey(i => i.WarehouseLocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

}
