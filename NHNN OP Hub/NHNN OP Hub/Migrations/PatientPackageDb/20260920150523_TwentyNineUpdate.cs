using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NHNN_OP_Hub.Migrations.PatientPackageDb
{
    /// <inheritdoc />
    public partial class TwentyNineUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "History_Changes",
                table: "PatientPackages",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "History_Changes",
                table: "PatientPackages");
        }
    }
}
