using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ders_Kitabı_ve_Not_Takas__Paylaşım_Platformu.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomUniversityName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomUniversityName",
                table: "Listings",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomUniversityName",
                table: "Listings");
        }
    }
}
