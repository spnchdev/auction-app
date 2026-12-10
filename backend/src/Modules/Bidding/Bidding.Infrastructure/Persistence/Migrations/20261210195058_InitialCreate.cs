using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bidding.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "bidding");

            migrationBuilder.CreateTable(
                name: "bids",
                schema: "bidding",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    lot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bidder_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    is_auto_bid = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bids", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "proxy_bids",
                schema: "bidding",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    lot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bidder_id = table.Column<Guid>(type: "uuid", nullable: false),
                    max_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    held_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proxy_bids", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_bids_bidder_lot",
                schema: "bidding",
                table: "bids",
                columns: new[] { "bidder_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_bids_lot_created_at",
                schema: "bidding",
                table: "bids",
                columns: new[] { "lot_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_proxy_bids_lot_bidder_active",
                schema: "bidding",
                table: "proxy_bids",
                columns: new[] { "lot_id", "bidder_id" },
                unique: true,
                filter: "is_active = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bids",
                schema: "bidding");

            migrationBuilder.DropTable(
                name: "proxy_bids",
                schema: "bidding");
        }
    }
}
