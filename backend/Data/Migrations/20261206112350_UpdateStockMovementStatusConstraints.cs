using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateStockMovementStatusConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_Posting_Valid",
                table: "StockMovements");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_Status_Valid",
                table: "StockMovements");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_Posting_Valid",
                table: "StockMovements",
                sql: "(\r\n    \"Status\" = 'Posted'\r\n    AND \"PostedAtUtc\" IS NOT NULL\r\n    AND \"PostedByUserId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Draft', 'Cancelled')\r\n    AND \"PostedAtUtc\" IS NULL\r\n    AND \"PostedByUserId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'Transfer'\r\n    AND \"Status\" IN (\r\n        'PartiallyDispatched',\r\n        'InTransit',\r\n        'PartiallyReceived'\r\n    )\r\n    AND \"PostedAtUtc\" IS NULL\r\n    AND \"PostedByUserId\" IS NULL\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_Status_Valid",
                table: "StockMovements",
                sql: "\"Status\" IN (\r\n    'Draft',\r\n    'Posted',\r\n    'Cancelled',\r\n    'PartiallyDispatched',\r\n    'InTransit',\r\n    'PartiallyReceived'\r\n)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_Posting_Valid",
                table: "StockMovements");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_Status_Valid",
                table: "StockMovements");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_Posting_Valid",
                table: "StockMovements",
                sql: "(\r\n    \"Status\" = 'Posted'\r\n    AND \"PostedAtUtc\" IS NOT NULL\r\n    AND \"PostedByUserId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Draft', 'Cancelled')\r\n    AND \"PostedAtUtc\" IS NULL\r\n    AND \"PostedByUserId\" IS NULL\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_Status_Valid",
                table: "StockMovements",
                sql: "\"Status\" IN (\r\n    'Draft',\r\n    'Posted',\r\n    'Cancelled'\r\n)");
        }
    }
}
