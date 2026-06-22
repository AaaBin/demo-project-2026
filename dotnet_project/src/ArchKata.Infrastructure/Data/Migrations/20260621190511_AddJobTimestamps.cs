using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArchKata.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddJobTimestamps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "phase_transition_jobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartedAt",
                table: "phase_transition_jobs",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "phase_transition_jobs");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "phase_transition_jobs");
        }
    }
}
