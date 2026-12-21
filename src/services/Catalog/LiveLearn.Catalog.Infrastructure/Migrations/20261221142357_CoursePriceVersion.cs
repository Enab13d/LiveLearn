using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiveLearn.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CoursePriceVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PriceVersion",
                table: "courses",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceVersion",
                table: "courses");
        }
    }
}
