using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Sales.Migrations
{
    /// <inheritdoc />
    public partial class InitialSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sales");

            migrationBuilder.CreateTable(
                name: "OrderStatus",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderStatus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderStatus_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderStatus_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderStatus_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesType",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesType", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalesType_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesType_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesType_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Unit",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Unit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Unit_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Unit_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Unit_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrder",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RahkaranProformaId = table.Column<long>(type: "bigint", nullable: true),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    OrderDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SalesTypeId = table.Column<int>(type: "int", nullable: false),
                    OrderStatusId = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrder", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalesOrder_OrderStatus_OrderStatusId",
                        column: x => x.OrderStatusId,
                        principalSchema: "sales",
                        principalTable: "OrderStatus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrder_SalesType_SalesTypeId",
                        column: x => x.SalesTypeId,
                        principalSchema: "sales",
                        principalTable: "SalesType",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrder_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrder_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrder_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderItem",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SalesOrderId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderItem", x => x.Id);
                    table.CheckConstraint("CK_SalesOrderItem_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_SalesOrderItem_SalesOrder_SalesOrderId",
                        column: x => x.SalesOrderId,
                        principalSchema: "sales",
                        principalTable: "SalesOrder",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SalesOrderItem_Unit_UnitId",
                        column: x => x.UnitId,
                        principalSchema: "sales",
                        principalTable: "Unit",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderItem_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderItem_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesOrderItem_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "sales",
                table: "OrderStatus",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "ModifiedAt", "ModifiedBy", "Title" },
                values: new object[] { 1, "registered", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, null, null, "ثبت شده" });

            migrationBuilder.InsertData(
                schema: "sales",
                table: "SalesType",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "ModifiedAt", "ModifiedBy", "Title" },
                values: new object[] { 1, "standard", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, null, null, "عادی" });

            migrationBuilder.InsertData(
                schema: "sales",
                table: "Unit",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "DeletedAt", "DeletedBy", "ModifiedAt", "ModifiedBy", "Title" },
                values: new object[] { 1, "piece", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, null, null, "عدد" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatus_Code",
                schema: "sales",
                table: "OrderStatus",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatus_CreatedBy",
                schema: "sales",
                table: "OrderStatus",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatus_DeletedBy",
                schema: "sales",
                table: "OrderStatus",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatus_ModifiedBy",
                schema: "sales",
                table: "OrderStatus",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_CreatedBy",
                schema: "sales",
                table: "SalesOrder",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_DeletedBy",
                schema: "sales",
                table: "SalesOrder",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_ModifiedBy",
                schema: "sales",
                table: "SalesOrder",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_OrderNumber",
                schema: "sales",
                table: "SalesOrder",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_OrderStatusId",
                schema: "sales",
                table: "SalesOrder",
                column: "OrderStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_RahkaranProformaId",
                schema: "sales",
                table: "SalesOrder",
                column: "RahkaranProformaId",
                unique: true,
                filter: "[RahkaranProformaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrder_SalesTypeId",
                schema: "sales",
                table: "SalesOrder",
                column: "SalesTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderItem_CreatedBy",
                schema: "sales",
                table: "SalesOrderItem",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderItem_DeletedBy",
                schema: "sales",
                table: "SalesOrderItem",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderItem_ModifiedBy",
                schema: "sales",
                table: "SalesOrderItem",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderItem_SalesOrderId",
                schema: "sales",
                table: "SalesOrderItem",
                column: "SalesOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrderItem_UnitId",
                schema: "sales",
                table: "SalesOrderItem",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesType_Code",
                schema: "sales",
                table: "SalesType",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesType_CreatedBy",
                schema: "sales",
                table: "SalesType",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesType_DeletedBy",
                schema: "sales",
                table: "SalesType",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_SalesType_ModifiedBy",
                schema: "sales",
                table: "SalesType",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Unit_Code",
                schema: "sales",
                table: "Unit",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Unit_CreatedBy",
                schema: "sales",
                table: "Unit",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Unit_DeletedBy",
                schema: "sales",
                table: "Unit",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Unit_ModifiedBy",
                schema: "sales",
                table: "Unit",
                column: "ModifiedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesOrderItem",
                schema: "sales");

            migrationBuilder.DropTable(
                name: "SalesOrder",
                schema: "sales");

            migrationBuilder.DropTable(
                name: "Unit",
                schema: "sales");

            migrationBuilder.DropTable(
                name: "OrderStatus",
                schema: "sales");

            migrationBuilder.DropTable(
                name: "SalesType",
                schema: "sales");
        }
    }
}
