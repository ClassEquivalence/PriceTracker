using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PriceTracker.Migrations
{
    /// <inheritdoc />
    public partial class UseCycleControlTimings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastTimeFullStarted",
                table: "CitilinkParsingExecutionStateEntity",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastTimePartialStarted",
                table: "CitilinkParsingExecutionStateEntity",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PartialCycleRemainingRequestsQuota",
                table: "CitilinkParsingExecutionStateEntity",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastTimeFullStarted",
                table: "CitilinkParsingExecutionStateEntity");

            migrationBuilder.DropColumn(
                name: "LastTimePartialStarted",
                table: "CitilinkParsingExecutionStateEntity");

            migrationBuilder.DropColumn(
                name: "PartialCycleRemainingRequestsQuota",
                table: "CitilinkParsingExecutionStateEntity");
        }
    }
}
