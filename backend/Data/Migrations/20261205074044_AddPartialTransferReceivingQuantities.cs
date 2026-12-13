using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPartialTransferReceivingQuantities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DispatchedQuantity",
                table: "StockMovementItems",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReceivedQuantity",
                table: "StockMovementItems",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql(
                """
                UPDATE "StockMovementItems" AS item
                SET
                    "DispatchedQuantity" = item."Quantity",
                    "ReceivedQuantity" = item."Quantity"
                FROM "StockMovements" AS movement
                WHERE item."StockMovementId" = movement."Id"
                  AND movement."MovementType" = 'Transfer'
                  AND movement."Status" = 'Posted';
                """);


            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovementItems_TransferQuantities_Valid",
                table: "StockMovementItems",
                sql: "\"DispatchedQuantity\" >= 0\r\nAND \"ReceivedQuantity\" >= 0\r\nAND \"ReceivedQuantity\" <= \"DispatchedQuantity\"\r\nAND \"DispatchedQuantity\" <= \"Quantity\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovementItems_TransferQuantities_Valid",
                table: "StockMovementItems");

            migrationBuilder.DropColumn(
                name: "DispatchedQuantity",
                table: "StockMovementItems");

            migrationBuilder.DropColumn(
                name: "ReceivedQuantity",
                table: "StockMovementItems");
        }
    }
}
