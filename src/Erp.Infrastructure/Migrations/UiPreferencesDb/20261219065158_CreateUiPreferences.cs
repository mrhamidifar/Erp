using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Migrations.UiPreferencesDb
{
    /// <inheritdoc />
    public partial class CreateUiPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ui");

            migrationBuilder.CreateTable(
                name: "UserGridView",
                schema: "ui",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    GridKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HiddenColumnsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ColumnOrderJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    SortProperty = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SortDescending = table.Column<bool>(type: "bit", nullable: false),
                    FiltersJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserGridView", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserGridView_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserGridView_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserGridView_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserGridView_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserPinnedRecord",
                schema: "ui",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RecordType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Subtitle = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedBy = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPinnedRecord", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserPinnedRecord_User_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserPinnedRecord_User_DeletedBy",
                        column: x => x.DeletedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserPinnedRecord_User_ModifiedBy",
                        column: x => x.ModifiedBy,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserPinnedRecord_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserGridView_CreatedBy",
                schema: "ui",
                table: "UserGridView",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserGridView_DeletedBy",
                schema: "ui",
                table: "UserGridView",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserGridView_ModifiedBy",
                schema: "ui",
                table: "UserGridView",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserGridView_UserId_GridKey_Name",
                schema: "ui",
                table: "UserGridView",
                columns: new[] { "UserId", "GridKey", "Name" },
                unique: true,
                filter: "[DeletedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserPinnedRecord_CreatedBy",
                schema: "ui",
                table: "UserPinnedRecord",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserPinnedRecord_DeletedBy",
                schema: "ui",
                table: "UserPinnedRecord",
                column: "DeletedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserPinnedRecord_ModifiedBy",
                schema: "ui",
                table: "UserPinnedRecord",
                column: "ModifiedBy");

            migrationBuilder.CreateIndex(
                name: "IX_UserPinnedRecord_UserId_RecordType_RecordId",
                schema: "ui",
                table: "UserPinnedRecord",
                columns: new[] { "UserId", "RecordType", "RecordId" },
                unique: true,
                filter: "[DeletedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserGridView",
                schema: "ui");

            migrationBuilder.DropTable(
                name: "UserPinnedRecord",
                schema: "ui");
        }
    }
}
