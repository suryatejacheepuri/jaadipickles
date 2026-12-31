using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodCommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffRoleAndOfflineSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Channel",
                schema: "sales",
                table: "Orders",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Online");

            migrationBuilder.AddColumn<decimal>(
                name: "OfflineCashAmount",
                schema: "sales",
                table: "Orders",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OfflineUpiAmount",
                schema: "sales",
                table: "Orders",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ServedByUserId",
                schema: "sales",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "auth",
                table: "Roles",
                columns: new[] { "Id", "Description", "Name", "NormalizedName" },
                values: new object[] { new Guid("6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a05"), "Offline stall counter sales", "Staff", "STAFF" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Channel_PlacedAtUtc",
                schema: "sales",
                table: "Orders",
                columns: new[] { "Channel", "PlacedAtUtc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ServedByUserId",
                schema: "sales",
                table: "Orders",
                column: "ServedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Users_ServedByUserId",
                schema: "sales",
                table: "Orders",
                column: "ServedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Users_ServedByUserId",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Channel_PlacedAtUtc",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_ServedByUserId",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DeleteData(
                schema: "auth",
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("6f1c1a52-2b8e-4c7c-9d55-2f3c3a8b0a05"));

            migrationBuilder.DropColumn(
                name: "Channel",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "OfflineCashAmount",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "OfflineUpiAmount",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ServedByUserId",
                schema: "sales",
                table: "Orders");
        }
    }
}
