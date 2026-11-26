
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    public partial class AlignNormalizedSkuIndexExpression : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remove the old expression index.
            migrationBuilder.Sql("""
                DROP INDEX "UX_Products_SKU_Normalized";
                """);

            // Create an index matching the actual EF Core SQL expression.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "UX_Products_SKU_Normalized"
                ON "Products" (
                    LOWER(BTRIM("SKU", E' \t\n\r'))
                );
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Remove the updated expression index.
            migrationBuilder.Sql("""
                DROP INDEX "UX_Products_SKU_Normalized";
                """);

            // Restore the previous expression index.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX "UX_Products_SKU_Normalized"
                ON "Products" (LOWER(TRIM("SKU")));
                """);
        }
    }
}
