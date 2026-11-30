using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiveLearn.Payment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OrderPaymentAggregateVersion : Migration
    {
        // Hand-edited: EF scaffolds a rename of the old xmin shadow token, but xmin is a Postgres system
        // column that can't be renamed or altered, so the new token is a plain added column.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "order_payments",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "order_payments");
        }
    }
}
