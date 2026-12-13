using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStockMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StockMovements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReferenceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MovementType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SourceWarehouseId = table.Column<int>(type: "integer", nullable: true),
                    DestinationWarehouseId = table.Column<int>(type: "integer", nullable: true),
                    ReversalOfMovementId = table.Column<int>(type: "integer", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    PostedByUserId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PostedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovements", x => x.Id);
                    table.CheckConstraint("CK_StockMovements_MovementType_Valid", "\"MovementType\" IN (\r\n    'OpeningStock',\r\n    'StockIn',\r\n    'StockOut',\r\n    'AdjustmentIn',\r\n    'AdjustmentOut',\r\n    'Transfer',\r\n    'Reversal'\r\n)");
                    table.CheckConstraint("CK_StockMovements_Posting_Valid", "(\r\n    \"Status\" = 'Posted'\r\n    AND \"PostedAtUtc\" IS NOT NULL\r\n    AND \"PostedByUserId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"Status\" IN ('Draft', 'Cancelled')\r\n    AND \"PostedAtUtc\" IS NULL\r\n    AND \"PostedByUserId\" IS NULL\r\n)");
                    table.CheckConstraint("CK_StockMovements_ReferenceNumber_NotEmpty", "length(trim(\"ReferenceNumber\")) > 0");
                    table.CheckConstraint("CK_StockMovements_Reversal_Reference", "(\r\n    \"MovementType\" = 'Reversal'\r\n    AND \"ReversalOfMovementId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" <> 'Reversal'\r\n    AND \"ReversalOfMovementId\" IS NULL\r\n)");
                    table.CheckConstraint("CK_StockMovements_Status_Valid", "\"Status\" IN (\r\n    'Draft',\r\n    'Posted',\r\n    'Cancelled'\r\n)");
                    table.CheckConstraint("CK_StockMovements_Warehouses_Valid", "(\r\n    \"MovementType\" IN (\r\n        'OpeningStock',\r\n        'StockIn',\r\n        'AdjustmentIn'\r\n    )\r\n    AND \"SourceWarehouseId\" IS NULL\r\n    AND \"DestinationWarehouseId\" IS NOT NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" IN (\r\n        'StockOut',\r\n        'AdjustmentOut'\r\n    )\r\n    AND \"SourceWarehouseId\" IS NOT NULL\r\n    AND \"DestinationWarehouseId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'Transfer'\r\n    AND \"SourceWarehouseId\" IS NOT NULL\r\n    AND \"DestinationWarehouseId\" IS NOT NULL\r\n    AND \"SourceWarehouseId\" <> \"DestinationWarehouseId\"\r\n)\r\nOR\r\n(\r\n    \"MovementType\" = 'Reversal'\r\n    AND (\r\n        \"SourceWarehouseId\" IS NOT NULL\r\n        OR \"DestinationWarehouseId\" IS NOT NULL\r\n    )\r\n    AND (\r\n        \"SourceWarehouseId\" IS NULL\r\n        OR \"DestinationWarehouseId\" IS NULL\r\n        OR \"SourceWarehouseId\" <> \"DestinationWarehouseId\"\r\n    )\r\n)");
                    table.ForeignKey(
                        name: "FK_StockMovements_StockMovements_ReversalOfMovementId",
                        column: x => x.ReversalOfMovementId,
                        principalTable: "StockMovements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_Users_PostedByUserId",
                        column: x => x.PostedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_Warehouses_DestinationWarehouseId",
                        column: x => x.DestinationWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_Warehouses_SourceWarehouseId",
                        column: x => x.SourceWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockMovementItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StockMovementId = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    SourceLocationId = table.Column<int>(type: "integer", nullable: true),
                    DestinationLocationId = table.Column<int>(type: "integer", nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovementItems", x => x.Id);
                    table.CheckConstraint("CK_StockMovementItems_Location_Required", "\"SourceLocationId\" IS NOT NULL\r\nOR \"DestinationLocationId\" IS NOT NULL");
                    table.CheckConstraint("CK_StockMovementItems_Locations_Different", "\"SourceLocationId\" IS NULL\r\nOR \"DestinationLocationId\" IS NULL\r\nOR \"SourceLocationId\" <> \"DestinationLocationId\"");
                    table.CheckConstraint("CK_StockMovementItems_Quantity_Positive", "\"Quantity\" > 0");
                    table.ForeignKey(
                        name: "FK_StockMovementItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovementItems_StockMovements_StockMovementId",
                        column: x => x.StockMovementId,
                        principalTable: "StockMovements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovementItems_WarehouseLocations_DestinationLocationId",
                        column: x => x.DestinationLocationId,
                        principalTable: "WarehouseLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovementItems_WarehouseLocations_SourceLocationId",
                        column: x => x.SourceLocationId,
                        principalTable: "WarehouseLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovementItems_DestinationLocation",
                table: "StockMovementItems",
                column: "DestinationLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovementItems_Product",
                table: "StockMovementItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovementItems_SourceLocation",
                table: "StockMovementItems",
                column: "SourceLocationId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovementItems_StockMovement",
                table: "StockMovementItems",
                column: "StockMovementId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_CreatedAtUtc",
                table: "StockMovements",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_CreatedByUserId",
                table: "StockMovements",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_DestinationWarehouse",
                table: "StockMovements",
                column: "DestinationWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_PostedByUserId",
                table: "StockMovements",
                column: "PostedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_SourceWarehouse",
                table: "StockMovements",
                column: "SourceWarehouseId");

            migrationBuilder.CreateIndex(
                name: "UX_StockMovements_ReferenceNumber",
                table: "StockMovements",
                column: "ReferenceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_StockMovements_ReversalOfMovement",
                table: "StockMovements",
                column: "ReversalOfMovementId",
                unique: true,
                filter: "\"ReversalOfMovementId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockMovementItems");

            migrationBuilder.DropTable(
                name: "StockMovements");
        }
    }
}
