using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ders_Kitabı_ve_Not_Takas__Paylaşım_Platformu.Migrations
{
    /// <inheritdoc />
    public partial class MakeCourseOptionalAndAddCustomName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "CourseId",
                table: "Listings",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "CustomCourseName",
                table: "Listings",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomCourseName",
                table: "Listings");

            migrationBuilder.AlterColumn<int>(
                name: "CourseId",
                table: "Listings",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
