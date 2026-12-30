using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ders_Kitabı_ve_Not_Takas__Paylaşım_Platformu.Migrations
{
    /// <inheritdoc />
    public partial class AddTradeOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "CommentId",
                table: "Notifications",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "TradeOfferId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Notifications",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "TradeOffers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ListingId = table.Column<int>(type: "int", nullable: false),
                    OfferedListingId = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TradeOffers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TradeOffers_Listings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "Listings",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TradeOffers_Listings_OfferedListingId",
                        column: x => x.OfferedListingId,
                        principalTable: "Listings",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_TradeOfferId",
                table: "Notifications",
                column: "TradeOfferId");

            migrationBuilder.CreateIndex(
                name: "IX_TradeOffers_ListingId",
                table: "TradeOffers",
                column: "ListingId");

            migrationBuilder.CreateIndex(
                name: "IX_TradeOffers_OfferedListingId",
                table: "TradeOffers",
                column: "OfferedListingId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_TradeOffers_TradeOfferId",
                table: "Notifications",
                column: "TradeOfferId",
                principalTable: "TradeOffers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_TradeOffers_TradeOfferId",
                table: "Notifications");

            migrationBuilder.DropTable(
                name: "TradeOffers");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_TradeOfferId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "TradeOfferId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Notifications");

            migrationBuilder.AlterColumn<int>(
                name: "CommentId",
                table: "Notifications",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
