using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodCommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase8SecurityHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LockoutStreak",
                schema: "auth",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "RateLimitCounters",
                schema: "platform",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "varchar(256)", unicode: false, maxLength: 256, nullable: false),
                    WindowStartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PermitCount = table.Column<int>(type: "int", nullable: false),
                    WindowSeconds = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RateLimitCounters", x => x.PartitionKey);
                    table.CheckConstraint("CK_RateLimitCounters_PermitCount", "[PermitCount] >= 0");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_LockoutStreak",
                schema: "auth",
                table: "Users",
                sql: "[LockoutStreak] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RateLimitCounters",
                schema: "platform");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_LockoutStreak",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LockoutStreak",
                schema: "auth",
                table: "Users");
        }
    }
}
