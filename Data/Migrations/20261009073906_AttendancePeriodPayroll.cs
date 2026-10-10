using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendancePeriodPayroll : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AbsentDays",
                table: "PayrollLine",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "DailyWage",
                table: "PayrollLine",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidDayFraction",
                table: "PayrollLine",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "PartialDays",
                table: "PayrollLine",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PresentDays",
                table: "PayrollLine",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UnrecordedDays",
                table: "PayrollLine",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "UsesAttendancePeriod",
                table: "Payroll",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AbsentDays",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "DailyWage",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "PaidDayFraction",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "PartialDays",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "PresentDays",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "UnrecordedDays",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "UsesAttendancePeriod",
                table: "Payroll");
        }
    }
}
