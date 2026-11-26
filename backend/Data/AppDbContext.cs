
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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


        // Map Category to the existing lowercase PostgreSQL table.
        modelBuilder.Entity<Category>()
                .ToTable("categories");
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

}
