using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiveLearn.Enrollment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CourseFreeEnrollmentFacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "course_revisions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "course_revisions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "course_revisions",
                type: "numeric(19,4)",
                precision: 19,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PriceVersion",
                table: "course_revisions",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "course_revisions");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "course_revisions");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "course_revisions");

            migrationBuilder.DropColumn(
                name: "PriceVersion",
                table: "course_revisions");
        }
    }
}
