using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserBranchAndWarehouseAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.CreateTable(
                name: "UserBranchAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    BranchId = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeactivatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AssignedByUserId = table.Column<int>(type: "integer", nullable: false),
                    DeactivatedByUserId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserBranchAssignments", x => x.Id);
                    table.CheckConstraint("CK_UserBranchAssignments_Deactivation", "(\r\n    \"IsActive\" = TRUE\r\n    AND \"DeactivatedAtUtc\" IS NULL\r\n    AND \"DeactivatedByUserId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"IsActive\" = FALSE\r\n    AND \"DeactivatedAtUtc\" IS NOT NULL\r\n    AND \"DeactivatedByUserId\" IS NOT NULL\r\n)");
                    table.ForeignKey(
                        name: "FK_UserBranchAssignments_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserBranchAssignments_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserBranchAssignments_Users_DeactivatedByUserId",
                        column: x => x.DeactivatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserBranchAssignments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserWarehouseAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    WarehouseId = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeactivatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AssignedByUserId = table.Column<int>(type: "integer", nullable: false),
                    DeactivatedByUserId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserWarehouseAssignments", x => x.Id);
                    table.CheckConstraint("CK_UserWarehouseAssignments_Deactivation", "(\r\n    \"IsActive\" = TRUE\r\n    AND \"DeactivatedAtUtc\" IS NULL\r\n    AND \"DeactivatedByUserId\" IS NULL\r\n)\r\nOR\r\n(\r\n    \"IsActive\" = FALSE\r\n    AND \"DeactivatedAtUtc\" IS NOT NULL\r\n    AND \"DeactivatedByUserId\" IS NOT NULL\r\n)");
                    table.ForeignKey(
                        name: "FK_UserWarehouseAssignments_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserWarehouseAssignments_Users_DeactivatedByUserId",
                        column: x => x.DeactivatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserWarehouseAssignments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserWarehouseAssignments_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });


            migrationBuilder.CreateIndex(
                name: "IX_UserBranchAssignments_AssignedByUserId",
                table: "UserBranchAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserBranchAssignments_Branch",
                table: "UserBranchAssignments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_UserBranchAssignments_DeactivatedByUserId",
                table: "UserBranchAssignments",
                column: "DeactivatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserBranchAssignments_User_Active",
                table: "UserBranchAssignments",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "UX_UserBranchAssignments_Active",
                table: "UserBranchAssignments",
                columns: new[] { "UserId", "BranchId" },
                unique: true,
                filter: "\"IsActive\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_UserWarehouseAssignments_AssignedByUserId",
                table: "UserWarehouseAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserWarehouseAssignments_DeactivatedByUserId",
                table: "UserWarehouseAssignments",
                column: "DeactivatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserWarehouseAssignments_User_Active",
                table: "UserWarehouseAssignments",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_UserWarehouseAssignments_Warehouse",
                table: "UserWarehouseAssignments",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "UX_UserWarehouseAssignments_Active",
                table: "UserWarehouseAssignments",
                columns: new[] { "UserId", "WarehouseId" },
                unique: true,
                filter: "\"IsActive\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserBranchAssignments");

            migrationBuilder.DropTable(
                name: "UserWarehouseAssignments");


        }
    }
}
