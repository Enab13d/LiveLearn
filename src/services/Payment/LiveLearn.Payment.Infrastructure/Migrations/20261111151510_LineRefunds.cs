using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiveLearn.Payment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LineRefunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsEnrolled",
                table: "order_payment_lines",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RefundId",
                table: "order_payment_lines",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "order_payment_lines",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsEnrolled",
                table: "order_payment_lines");

            migrationBuilder.DropColumn(
                name: "RefundId",
                table: "order_payment_lines");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "order_payment_lines");
        }
    }
}
