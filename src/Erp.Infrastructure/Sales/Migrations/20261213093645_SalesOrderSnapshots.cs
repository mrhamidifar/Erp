using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Sales.Migrations
{
    /// <inheritdoc />
    public partial class SalesOrderSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                schema: "sales",
                table: "SalesOrderItem",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductNumber",
                schema: "sales",
                table: "SalesOrderItem",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                schema: "sales",
                table: "SalesOrder",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerNumber",
                schema: "sales",
                table: "SalesOrder",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProductName",
                schema: "sales",
                table: "SalesOrderItem");

            migrationBuilder.DropColumn(
                name: "ProductNumber",
                schema: "sales",
                table: "SalesOrderItem");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                schema: "sales",
                table: "SalesOrder");

            migrationBuilder.DropColumn(
                name: "CustomerNumber",
                schema: "sales",
                table: "SalesOrder");
        }
    }
}
