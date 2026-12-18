using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Sales.Migrations
{
    /// <inheritdoc />
    public partial class SalesHeaderGroupAndYearNumbering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ItemNumber",
                schema: "sales",
                table: "SalesOrderItem",
                type: "varchar(11)",
                unicode: false,
                maxLength: 11,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "HeaderProductGroupId",
                schema: "sales",
                table: "SalesOrder",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SalesOrderYearCounter",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PersianYear = table.Column<int>(type: "int", nullable: false),
                    LastValue = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderYearCounter", x => x.Id);
                    table.CheckConstraint("CK_SalesOrderYearCounter_LastValue", "[LastValue] >= 0 AND [LastValue] <= 9999");
                    table.ForeignKey(
                        name: "FK_SalesOrderYearCounter_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderYearCounter_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderYearCounter_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderItem_ItemNumber",
                schema: "sales",
                table: "SalesOrderItem",
                column: "ItemNumber",
                unique: true,
                filter: "[ItemNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderYearCounter_CreatedBy",
                schema: "sales",
                table: "SalesOrderYearCounter",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderYearCounter_DeletedBy",
                schema: "sales",
                table: "SalesOrderYearCounter",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderYearCounter_ModifiedBy",
                schema: "sales",
                table: "SalesOrderYearCounter",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderYearCounter_PersianYear",
                schema: "sales",
                table: "SalesOrderYearCounter",
                column: "PersianYear",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesOrderYearCounter",
                schema: "sales");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrderItem_ItemNumber",
                schema: "sales",
                table: "SalesOrderItem");

            migrationBuilder.DropColumn(
                name: "ItemNumber",
                schema: "sales",
                table: "SalesOrderItem");

            migrationBuilder.DropColumn(
                name: "HeaderProductGroupId",
                schema: "sales",
                table: "SalesOrder");
        }
    }
}
