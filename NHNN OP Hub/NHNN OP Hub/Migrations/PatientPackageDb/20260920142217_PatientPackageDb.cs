using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NHNN_OP_Hub.Migrations.PatientPackageDb
{
    /// <inheritdoc />
    public partial class PatientPackageDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "RxCost",
                table: "PatientPackages",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(float),
                oldType: "real");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<float>(
                name: "RxCost",
                table: "PatientPackages",
                type: "real",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");
        }
    }
}
