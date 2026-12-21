using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiveLearn.Ordering.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CoursePriceVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceUpdatedAt",
                table: "course_projections");

            migrationBuilder.AddColumn<long>(
                name: "PriceVersion",
                table: "course_projections",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceVersion",
                table: "course_projections");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PriceUpdatedAt",
                table: "course_projections",
                type: "timestamp with time zone",
                nullable: true);
        }
    }
}
