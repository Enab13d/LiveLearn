using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiveLearn.Payment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PayoutRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PayoutRunItemId",
                table: "earnings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "payout_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Period = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    PlatformPayoutAmount_Amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: true),
                    PlatformPayoutAmount_Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payout_runs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "payout_run_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PayoutRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    TutorId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderLineIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    StripeTransferId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Amount_Amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    Amount_Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payout_run_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payout_run_items_payout_runs_PayoutRunId",
                        column: x => x.PayoutRunId,
                        principalTable: "payout_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_earnings_PayoutRunItemId",
                table: "earnings",
                column: "PayoutRunItemId");

            migrationBuilder.CreateIndex(
                name: "IX_payout_run_items_PayoutRunId",
                table: "payout_run_items",
                column: "PayoutRunId");

            migrationBuilder.CreateIndex(
                name: "IX_payout_runs_Period",
                table: "payout_runs",
                column: "Period",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payout_run_items");

            migrationBuilder.DropTable(
                name: "payout_runs");

            migrationBuilder.DropIndex(
                name: "IX_earnings_PayoutRunItemId",
                table: "earnings");

            migrationBuilder.DropColumn(
                name: "PayoutRunItemId",
                table: "earnings");
        }
    }
}
