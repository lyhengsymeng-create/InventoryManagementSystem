using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStockConditionTransfer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_Warehouses_Valid",
                table: "StockMovements");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_Warehouses_Valid",
                table: "StockMovements",
                sql: "(\r\n    \"MovementType\" IN (\r\n        'OpeningStock',\r\n        'StockIn',\r\n        'AdjustmentIn'\r\n    )\r\n    AND \"SourceWarehouseId\" IS NULL\r\n    AND \"DestinationWarehouseId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" IN (\r\n        'StockOut',\r\n        'AdjustmentOut'\r\n    )\r\n    AND \"SourceWarehouseId\" IS NOT NULL\r\n    AND \"DestinationWarehouseId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'Transfer'\r\n    AND \"SourceWarehouseId\" IS NOT NULL\r\n    AND \"DestinationWarehouseId\" IS NOT NULL\r\n    AND \"SourceWarehouseId\" <> \"DestinationWarehouseId\"\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'Reversal'\r\n    AND (\r\n        \"SourceWarehouseId\" IS NOT NULL\r\n        OR \"DestinationWarehouseId\" IS NOT NULL\r\n    )\r\n    AND (\r\n        \"SourceWarehouseId\" IS NULL\r\n        OR \"DestinationWarehouseId\" IS NULL\r\n        OR \"SourceWarehouseId\" <> \"DestinationWarehouseId\"\r\n    )\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'StockConditionTransfer'\r\n    AND \"SourceWarehouseId\" IS NOT NULL\r\n    AND \"DestinationWarehouseId\" IS NOT NULL\r\n    AND \"SourceWarehouseId\" = \"DestinationWarehouseId\"\r\n)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_Warehouses_Valid",
                table: "StockMovements");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_Warehouses_Valid",
                table: "StockMovements",
                sql: "(\r\n    \"MovementType\" IN (\r\n        'OpeningStock',\r\n        'StockIn',\r\n        'AdjustmentIn'\r\n    )\r\n    AND \"SourceWarehouseId\" IS NULL\r\n    AND \"DestinationWarehouseId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" IN (\r\n        'StockOut',\r\n        'AdjustmentOut'\r\n    )\r\n    AND \"SourceWarehouseId\" IS NOT NULL\r\n    AND \"DestinationWarehouseId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'Transfer'\r\n    AND \"SourceWarehouseId\" IS NOT NULL\r\n    AND \"DestinationWarehouseId\" IS NOT NULL\r\n    AND \"SourceWarehouseId\" <> \"DestinationWarehouseId\"\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'Reversal'\r\n    AND (\r\n        \"SourceWarehouseId\" IS NOT NULL\r\n        OR \"DestinationWarehouseId\" IS NOT NULL\r\n    )\r\n    AND (\r\n        \"SourceWarehouseId\" IS NULL\r\n        OR \"DestinationWarehouseId\" IS NULL\r\n        OR \"SourceWarehouseId\" <> \"DestinationWarehouseId\"\r\n    )\r\n)");
        }
    }
}
