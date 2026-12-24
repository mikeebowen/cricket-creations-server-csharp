using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CricketCreationsDatabase.Migrations
{
    /// <inheritdoc />
    public partial class AddResetCodeAttemptLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ResetCodeAttemptWindowStartUtc",
                table: "User",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResetCodeFailedAttempts",
                table: "User",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ResetCodeAttemptWindowStartUtc", "ResetCodeFailedAttempts" },
                values: new object[] { null, 0 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResetCodeAttemptWindowStartUtc",
                table: "User");

            migrationBuilder.DropColumn(
                name: "ResetCodeFailedAttempts",
                table: "User");
        }
    }
}
