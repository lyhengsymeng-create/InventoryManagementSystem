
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

    public DbSet<UserBranchAssignment> UserBranchAssignments
    => Set<UserBranchAssignment>();

    public DbSet<UserWarehouseAssignment> UserWarehouseAssignments
        => Set<UserWarehouseAssignment>();


    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<WarehouseLocation> WarehouseLocations
        => Set<WarehouseLocation>();

    public DbSet<WarehouseBranchAssignment> WarehouseBranchAssignments
        => Set<WarehouseBranchAssignment>();

    public DbSet<InventoryBalance> InventoryBalances
        => Set<InventoryBalance>();

    public DbSet<StockMovement> StockMovements
        => Set<StockMovement>();

    public DbSet<StockMovementItem> StockMovementItems
        => Set<StockMovementItem>();

    public DbSet<StockReservation> StockReservations
        => Set<StockReservation>();

    public DbSet<StockReconciliation> StockReconciliations
    => Set<StockReconciliation>();

    public DbSet<StockReconciliationItem> StockReconciliationItems
        => Set<StockReconciliationItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureProduct(modelBuilder);
        ConfigureCategory(modelBuilder);
        ConfigureUser(modelBuilder);
        ConfigureUserBranchAssignment(modelBuilder);
        ConfigureUserWarehouseAssignment(modelBuilder);
        ConfigureBranch(modelBuilder);
        ConfigureWarehouse(modelBuilder);
        ConfigureWarehouseLocation(modelBuilder);
        ConfigureWarehouseBranchAssignment(modelBuilder);
        ConfigureInventoryBalance(modelBuilder);

        ConfigureStockMovement(modelBuilder);
        ConfigureStockMovementItem(modelBuilder);
        ConfigureStockReservation(modelBuilder);

        ConfigureStockReconciliation(modelBuilder);
        ConfigureStockReconciliationItem(modelBuilder);

        modelBuilder.HasSequence<long>("StockMovementReferenceSequence")
          .StartsAt(1)
          .IncrementsBy(1);
        modelBuilder.HasSequence<long>("StockReservationReferenceSequence")
          .StartsAt(1)
          .IncrementsBy(1);
        modelBuilder.HasSequence<long>("StockReconciliationReferenceSequence")
          .StartsAt(1)
          .IncrementsBy(1);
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

    private static void ConfigureUserBranchAssignment(
    ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserBranchAssignment>(entity =>
        {
            entity.ToTable("UserBranchAssignments", table =>
            {
                table.HasCheckConstraint(
                    "CK_UserBranchAssignments_Deactivation",
                    """
                (
                    "IsActive" = TRUE
                    AND "DeactivatedAtUtc" IS NULL
                    AND "DeactivatedByUserId" IS NULL
                )
                OR
                (
                    "IsActive" = FALSE
                    AND "DeactivatedAtUtc" IS NOT NULL
                    AND "DeactivatedByUserId" IS NOT NULL
                )
                """);
            });

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.UserId,
                x.BranchId
            })
                .IsUnique()
                .HasFilter("\"IsActive\" = TRUE")
                .HasDatabaseName(
                    "UX_UserBranchAssignments_Active");

            entity.HasIndex(x => new
            {
                x.UserId,
                x.IsActive
            })
                .HasDatabaseName(
                    "IX_UserBranchAssignments_User_Active");

            entity.HasIndex(x => x.BranchId)
                .HasDatabaseName(
                    "IX_UserBranchAssignments_Branch");

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Branch>()
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.DeactivatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureUserWarehouseAssignment(
    ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserWarehouseAssignment>(entity =>
        {
            entity.ToTable("UserWarehouseAssignments", table =>
            {
                table.HasCheckConstraint(
                    "CK_UserWarehouseAssignments_Deactivation",
                    """
                (
                    "IsActive" = TRUE
                    AND "DeactivatedAtUtc" IS NULL
                    AND "DeactivatedByUserId" IS NULL
                )
                OR
                (
                    "IsActive" = FALSE
                    AND "DeactivatedAtUtc" IS NOT NULL
                    AND "DeactivatedByUserId" IS NOT NULL
                )
                """);
            });

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.UserId,
                x.WarehouseId
            })
                .IsUnique()
                .HasFilter("\"IsActive\" = TRUE")
                .HasDatabaseName(
                    "UX_UserWarehouseAssignments_Active");

            entity.HasIndex(x => new
            {
                x.UserId,
                x.IsActive
            })
                .HasDatabaseName(
                    "IX_UserWarehouseAssignments_User_Active");

            entity.HasIndex(x => x.WarehouseId)
                .HasDatabaseName(
                    "IX_UserWarehouseAssignments_Warehouse");

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Warehouse>()
                .WithMany()
                .HasForeignKey(x => x.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.DeactivatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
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
                .HasDatabaseName(
                    "IX_WarehouseBranchAssignments_Warehouse_Branch");

            entity.HasIndex(a => new { a.WarehouseId, a.BranchId })
                .IsUnique()
                .HasFilter("\"IsActive\" = TRUE")
                .HasDatabaseName(
                    "UX_WarehouseBranchAssignments_Active");

            entity.HasIndex(a => a.BranchId)
                .HasDatabaseName(
                    "IX_WarehouseBranchAssignments_Branch");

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

    private static void ConfigureStockMovement(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("StockMovements", table =>
            {
                table.HasCheckConstraint(
                    "CK_StockMovements_ReferenceNumber_NotEmpty",
                    "length(trim(\"ReferenceNumber\")) > 0");

                table.HasCheckConstraint(
                    "CK_StockMovements_MovementType_Valid",
                    """
                    "MovementType" IN (
                        'OpeningStock',
                        'StockIn',
                        'StockOut',
                        'AdjustmentIn',
                        'AdjustmentOut',
                        'Transfer',
                        'Reversal',
                        'StockConditionTransfer'
                    )
                    """);

               table.HasCheckConstraint(
                    "CK_StockMovements_Status_Valid",
                    """
                    "Status" IN (
                        'Draft',
                        'Posted',
                        'Cancelled',
                        'PartiallyDispatched',
                        'InTransit',
                        'PartiallyReceived'
                    )
                    """);

                table.HasCheckConstraint(
                    "CK_StockMovements_Warehouses_Valid",
                    """
                    (
                        "MovementType" IN (
                            'OpeningStock',
                            'StockIn',
                            'AdjustmentIn'
                        )
                        AND "SourceWarehouseId" IS NULL
                        AND "DestinationWarehouseId" IS NOT NULL
                    )
                    OR
                    (
                        "MovementType" IN (
                            'StockOut',
                            'AdjustmentOut'
                        )
                        AND "SourceWarehouseId" IS NOT NULL
                        AND "DestinationWarehouseId" IS NULL
                    )
                    OR
                    (
                        "MovementType" = 'Transfer'
                        AND "SourceWarehouseId" IS NOT NULL
                        AND "DestinationWarehouseId" IS NOT NULL
                        AND "SourceWarehouseId" <> "DestinationWarehouseId"
                    )
                    OR
                    (
                        "MovementType" = 'Reversal'
                        AND (
                            "SourceWarehouseId" IS NOT NULL
                            OR "DestinationWarehouseId" IS NOT NULL
                        )

                    )
                    OR
                    (
                        "MovementType" = 'StockConditionTransfer'
                        AND "SourceWarehouseId" IS NOT NULL
                        AND "DestinationWarehouseId" IS NOT NULL
                        AND "SourceWarehouseId" = "DestinationWarehouseId"
                    )
                    """);

                table.HasCheckConstraint(
                    "CK_StockMovements_Reversal_Reference",
                    """
                    (
                        "MovementType" = 'Reversal'
                        AND "ReversalOfMovementId" IS NOT NULL
                    )
                    OR
                    (
                        "MovementType" <> 'Reversal'
                        AND "ReversalOfMovementId" IS NULL
                    )
                    """);

                table.HasCheckConstraint(
                    "CK_StockMovements_Posting_Valid",
                    """
                    (
                        "Status" = 'Posted'
                        AND "PostedAtUtc" IS NOT NULL
                        AND "PostedByUserId" IS NOT NULL
                    )
                    OR
                    (
                        "Status" IN ('Draft', 'Cancelled')
                        AND "PostedAtUtc" IS NULL
                        AND "PostedByUserId" IS NULL
                    )
                    OR
                    (
                        "MovementType" = 'Transfer'
                        AND "Status" IN (
                            'PartiallyDispatched',
                            'InTransit',
                            'PartiallyReceived'
                        )
                        AND "PostedAtUtc" IS NULL
                        AND "PostedByUserId" IS NULL
                    )
                    """);
            });

            entity.HasKey(m => m.Id);

            entity.Property(m => m.ReferenceNumber)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(m => m.MovementType)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(m => m.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(m => m.Reason)
                .HasMaxLength(500);

            entity.Property(m => m.Notes)
                .HasMaxLength(2000);

            entity.Property(m => m.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(m => m.ReferenceNumber)
                .IsUnique()
                .HasDatabaseName(
                    "UX_StockMovements_ReferenceNumber");

            entity.HasIndex(m => m.CreatedAtUtc)
                .HasDatabaseName(
                    "IX_StockMovements_CreatedAtUtc");

            entity.HasIndex(m => m.SourceWarehouseId)
                .HasDatabaseName(
                    "IX_StockMovements_SourceWarehouse");

            entity.HasIndex(m => m.DestinationWarehouseId)
                .HasDatabaseName(
                    "IX_StockMovements_DestinationWarehouse");

            entity.HasIndex(m => m.ReversalOfMovementId)
                .IsUnique()
                .HasFilter("\"ReversalOfMovementId\" IS NOT NULL")
                .HasDatabaseName(
                    "UX_StockMovements_ReversalOfMovement");

            entity.HasOne(m => m.SourceWarehouse)
                .WithMany()
                .HasForeignKey(m => m.SourceWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.DestinationWarehouse)
                .WithMany()
                .HasForeignKey(m => m.DestinationWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.ReversalOfMovement)
                .WithOne(m => m.ReversalMovement)
                .HasForeignKey<StockMovement>(
                    m => m.ReversalOfMovementId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.CreatedByUser)
                .WithMany()
                .HasForeignKey(m => m.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.PostedByUser)
                .WithMany()
                .HasForeignKey(m => m.PostedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureStockMovementItem(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockMovementItem>(entity =>
        {
            entity.ToTable("StockMovementItems", table =>
            {
                table.HasCheckConstraint(
                    "CK_StockMovementItems_Quantity_Positive",
                    "\"Quantity\" > 0");

                table.HasCheckConstraint(
                    "CK_StockMovementItems_Location_Required",
                    """
                    "SourceLocationId" IS NOT NULL
                    OR "DestinationLocationId" IS NOT NULL
                    """);

                table.HasCheckConstraint(
                    "CK_StockMovementItems_Locations_Different",
                    """
                    "SourceLocationId" IS NULL
                    OR "DestinationLocationId" IS NULL
                    OR "SourceLocationId" <> "DestinationLocationId"
                    """);
                table.HasCheckConstraint(
                    "CK_StockMovementItems_TransferQuantities_Valid",
                    """
                    "DispatchedQuantity" >= 0
                    AND "ReceivedQuantity" >= 0
                    AND "ReceivedQuantity" <= "DispatchedQuantity"
                    AND "DispatchedQuantity" <= "Quantity"
                    """);
            });

            entity.HasKey(i => i.Id);

            entity.Property(i => i.Quantity)
                .HasPrecision(18, 3)
                .IsRequired();

            entity.Property(i => i.DispatchedQuantity)
                .HasPrecision(18, 3)
                .IsRequired();

            entity.Property(i => i.ReceivedQuantity)
                .HasPrecision(18, 3)
                .IsRequired();

            entity.HasIndex(i => i.StockMovementId)
                .HasDatabaseName(
                    "IX_StockMovementItems_StockMovement");

            entity.HasIndex(i => i.ProductId)
                .HasDatabaseName(
                    "IX_StockMovementItems_Product");

            entity.HasIndex(i => i.SourceLocationId)
                .HasDatabaseName(
                    "IX_StockMovementItems_SourceLocation");

            entity.HasIndex(i => i.DestinationLocationId)
                .HasDatabaseName(
                    "IX_StockMovementItems_DestinationLocation");

            entity.HasOne(i => i.StockMovement)
                .WithMany(m => m.Items)
                .HasForeignKey(i => i.StockMovementId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.SourceLocation)
                .WithMany()
                .HasForeignKey(i => i.SourceLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.DestinationLocation)
                .WithMany()
                .HasForeignKey(i => i.DestinationLocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureStockReservation(
    ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockReservation>(entity =>
        {
            entity.ToTable("StockReservations", table =>
            {
                table.HasCheckConstraint(
                    "CK_StockReservations_Quantity_Positive",
                    "\"Quantity\" > 0");

                table.HasCheckConstraint(
                    "CK_StockReservations_ReleasedQuantity_Valid",
                    "\"ReleasedQuantity\" >= 0 AND \"ReleasedQuantity\" <= \"Quantity\"");

                table.HasCheckConstraint(
                    "CK_StockReservations_Status_Valid",
                    """
                    "Status" IN ('Active', 'PartiallyReleased', 'Released')
                    """);

                            table.HasCheckConstraint(
                                "CK_StockReservations_Status_Consistent",
                                """
                    (
                        "Status" = 'Active'
                        AND "ReleasedQuantity" = 0
                    )
                    OR
                    (
                        "Status" = 'PartiallyReleased'
                        AND "ReleasedQuantity" > 0
                        AND "ReleasedQuantity" < "Quantity"
                    )
                    OR
                    (
                        "Status" = 'Released'
                        AND "ReleasedQuantity" = "Quantity"
                    )
                    """);
                        });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ReferenceNumber)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.ReferenceNumber)
                .IsUnique()
                .HasDatabaseName(
                    "UX_StockReservations_ReferenceNumber");

            entity.Property(x => x.Quantity)
                .HasPrecision(18, 3)
                .IsRequired();

            entity.Property(x => x.ReleasedQuantity)
                .HasPrecision(18, 3)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.Reason)
                .HasMaxLength(500);

            entity.Property(x => x.Notes)
                .HasMaxLength(1000);

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.Property(x => x.UpdatedAtUtc)
                .IsRequired();

            entity.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.WarehouseLocation)
                .WithMany()
                .HasForeignKey(x => x.WarehouseLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.ProductId,
                x.WarehouseLocationId,
                x.Status
            }).HasDatabaseName(
                "IX_StockReservations_Product_Location_Status");
        });
    }

    private static void ConfigureStockReconciliation(
    ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<StockReconciliation>();

        entity.ToTable("StockReconciliations", table =>
        {
            table.HasCheckConstraint(
                "CK_StockReconciliations_Status_Valid",
                """
            "Status" IN ('Draft', 'Posted', 'Cancelled')
            """);
        });

        entity.HasKey(x => x.Id);

        entity.Property(x => x.ReferenceNumber)
            .IsRequired()
            .HasMaxLength(50);

        entity.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        entity.Property(x => x.Reason)
            .HasMaxLength(500);

        entity.Property(x => x.Notes)
            .HasMaxLength(2000);

        entity.Property(x => x.CreatedAtUtc)
            .IsRequired();

        entity.Property(x => x.UpdatedAtUtc)
            .IsRequired();

        entity.HasIndex(x => x.ReferenceNumber)
            .IsUnique()
            .HasDatabaseName(
                "UX_StockReconciliations_ReferenceNumber");

        entity.HasIndex(x => new
        {
            x.WarehouseLocationId,
            x.Status,
            x.CreatedAtUtc
        })
            .HasDatabaseName(
                "IX_StockReconciliations_Location_Status_CreatedAtUtc");

        entity.HasOne(x => x.WarehouseLocation)
            .WithMany()
            .HasForeignKey(x => x.WarehouseLocationId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.PostedByUser)
            .WithMany()
            .HasForeignKey(x => x.PostedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasMany(x => x.Items)
            .WithOne(x => x.StockReconciliation)
            .HasForeignKey(x => x.StockReconciliationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    private static void ConfigureStockReconciliationItem(
    ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<StockReconciliationItem>();

        entity.ToTable("StockReconciliationItems", table =>
        {
            table.HasCheckConstraint(
                "CK_StockReconciliationItems_SystemQuantity_NonNegative",
                """
            "SystemQuantity" >= 0
            """);

            table.HasCheckConstraint(
                "CK_StockReconciliationItems_CountedQuantity_NonNegative",
                """
            "CountedQuantity" IS NULL
            OR "CountedQuantity" >= 0
            """);
        });

        entity.HasKey(x => x.Id);

        entity.Property(x => x.SystemQuantity)
            .HasPrecision(18, 3)
            .IsRequired();

        entity.Property(x => x.CountedQuantity)
            .HasPrecision(18, 3);

        entity.Property(x => x.Notes)
            .HasMaxLength(1000);

        entity.Property(x => x.CreatedAtUtc)
            .IsRequired();

        // One product can appear only once in a reconciliation.
        entity.HasIndex(x => new
        {
            x.StockReconciliationId,
            x.ProductId
        })
            .IsUnique()
            .HasDatabaseName(
                "UX_StockReconciliationItems_Reconciliation_Product");

        entity.HasIndex(x => x.ProductId)
            .HasDatabaseName(
                "IX_StockReconciliationItems_ProductId");

        entity.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Ignore(x => x.Variance);
    }
}
