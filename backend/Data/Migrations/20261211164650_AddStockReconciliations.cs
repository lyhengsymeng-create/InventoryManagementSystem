using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStockReconciliations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StockReconciliations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReferenceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    WarehouseLocationId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    PostedByUserId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PostedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockReconciliations", x => x.Id);
                    table.CheckConstraint("CK_StockReconciliations_Status_Valid", "\"Status\" IN ('Draft', 'Posted', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_StockReconciliations_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReconciliations_Users_PostedByUserId",
                        column: x => x.PostedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReconciliations_WarehouseLocations_WarehouseLocationId",
                        column: x => x.WarehouseLocationId,
                        principalTable: "WarehouseLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockReconciliationItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StockReconciliationId = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    SystemQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    CountedQuantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockReconciliationItems", x => x.Id);
                    table.CheckConstraint("CK_StockReconciliationItems_CountedQuantity_NonNegative", "\"CountedQuantity\" IS NULL\r\nOR \"CountedQuantity\" >= 0");
                    table.CheckConstraint("CK_StockReconciliationItems_SystemQuantity_NonNegative", "\"SystemQuantity\" >= 0");
                    table.ForeignKey(
                        name: "FK_StockReconciliationItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockReconciliationItems_StockReconciliations_StockReconcil~",
                        column: x => x.StockReconciliationId,
                        principalTable: "StockReconciliations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockReconciliationItems_ProductId",
                table: "StockReconciliationItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "UX_StockReconciliationItems_Reconciliation_Product",
                table: "StockReconciliationItems",
                columns: new[] { "StockReconciliationId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockReconciliations_CreatedByUserId",
                table: "StockReconciliations",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StockReconciliations_Location_Status_CreatedAtUtc",
                table: "StockReconciliations",
                columns: new[] { "WarehouseLocationId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StockReconciliations_PostedByUserId",
                table: "StockReconciliations",
                column: "PostedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_StockReconciliations_ReferenceNumber",
                table: "StockReconciliations",
                column: "ReferenceNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockReconciliationItems");

            migrationBuilder.DropTable(
                name: "StockReconciliations");
        }
    }
}
