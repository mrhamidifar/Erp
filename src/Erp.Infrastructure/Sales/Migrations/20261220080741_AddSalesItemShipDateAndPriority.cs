using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Sales.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesItemShipDateAndPriority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPriority",
                schema: "sales",
                table: "SalesOrderItem",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "SalesRequestedShipByDate",
                schema: "sales",
                table: "SalesOrderItem",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPriority",
                schema: "sales",
                table: "SalesOrderItem");

            migrationBuilder.DropColumn(
                name: "SalesRequestedShipByDate",
                schema: "sales",
                table: "SalesOrderItem");
        }
    }
}
