using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStockReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "StockReservationReferenceSequence");

            migrationBuilder.CreateTable(
                name: "StockReservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReferenceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    WarehouseLocationId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ReleasedQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockReservations", x => x.Id);
                    table.CheckConstraint("CK_StockReservations_Quantity_Positive", "\"Quantity\" > 0");
                    table.CheckConstraint("CK_StockReservations_ReleasedQuantity_Valid", "\"ReleasedQuantity\" >= 0 AND \"ReleasedQuantity\" <= \"Quantity\"");
                    table.CheckConstraint("CK_StockReservations_Status_Consistent", "(\r\n    \"Status\" = 'Active'\r\n    AND \"ReleasedQuantity\" = 0\r\n)\r\nOR\r\n(\r\n    \"Status\" = 'PartiallyReleased'\r\n    AND \"ReleasedQuantity\" > 0\r\n    AND \"ReleasedQuantity\" < \"Quantity\"\r\n)\r\nOR\r\n(\r\n    \"Status\" = 'Released'\r\n    AND \"ReleasedQuantity\" = \"Quantity\"\r\n)");
                    table.CheckConstraint("CK_StockReservations_Status_Valid", "\"Status\" IN ('Active', 'PartiallyReleased', 'Released')");
                    table.ForeignKey(
                        name: "FK_StockReservations_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReservations_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReservations_WarehouseLocations_WarehouseLocationId",
                        column: x => x.WarehouseLocationId,
                        principalTable: "WarehouseLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockReservations_CreatedByUserId",
                table: "StockReservations",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StockReservations_Product_Location_Status",
                table: "StockReservations",
                columns: new[] { "ProductId", "WarehouseLocationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StockReservations_WarehouseLocationId",
                table: "StockReservations",
                column: "WarehouseLocationId");

            migrationBuilder.CreateIndex(
                name: "UX_StockReservations_ReferenceNumber",
                table: "StockReservations",
                column: "ReferenceNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockReservations");

            migrationBuilder.DropSequence(
                name: "StockReservationReferenceSequence");
        }
    }
}
