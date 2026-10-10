using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "OvertimeRate",
                table: "PayrollLine",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("""
                UPDATE line
                SET line.OvertimeRate = CASE
                    WHEN hours.TotalHours > 0 AND ROUND(hours.TotalHours * worker.OvertimeRate, 2) <> line.Overtime
                        THEN ROUND(line.Overtime / hours.TotalHours, 2)
                    ELSE worker.OvertimeRate
                END
                FROM PayrollLine line
                INNER JOIN Worker worker ON worker.Id = line.WorkerId
                INNER JOIN Payroll period ON period.Id = line.PayrollId
                OUTER APPLY (
                    SELECT SUM(day.OvertimeHours) AS TotalHours
                    FROM Attendance day
                    WHERE day.WorkerId = line.WorkerId AND day.Date >= period.Start AND day.Date <= period.[End]
                ) hours;
                """);

            migrationBuilder.CreateTable(
                name: "AttendanceCorrection",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttendanceId = table.Column<int>(type: "int", nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: false),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    PreviousDayFraction = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    NewDayFraction = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    PreviousOvertimeHours = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    NewOvertimeHours = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    PreviousNotes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NewNotes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceCorrection", x => x.Id);
                    table.CheckConstraint("CK_AttendanceCorrection_Reason", "LEN(LTRIM(RTRIM([Reason])))>0");
                    table.ForeignKey(
                        name: "FK_AttendanceCorrection_Attendance_AttendanceId",
                        column: x => x.AttendanceId,
                        principalTable: "Attendance",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });



            migrationBuilder.CreateTable(
                name: "PayrollAttendanceCorrection",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttendanceCorrectionId = table.Column<int>(type: "int", nullable: false),
                    PayrollLineId = table.Column<int>(type: "int", nullable: false),
                    PreviousAbsenceDeduction = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewAbsenceDeduction = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PreviousOvertime = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewOvertime = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PreviousAdvanceDeduction = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewAdvanceDeduction = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PreviousNet = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NewNet = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollAttendanceCorrection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayrollAttendanceCorrection_AttendanceCorrection_AttendanceCorrectionId",
                        column: x => x.AttendanceCorrectionId,
                        principalTable: "AttendanceCorrection",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollAttendanceCorrection_PayrollLine_PayrollLineId",
                        column: x => x.PayrollLineId,
                        principalTable: "PayrollLine",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrection_AttendanceId_Id",
                table: "AttendanceCorrection",
                columns: new[] { "AttendanceId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollAttendanceCorrection_AttendanceCorrectionId_PayrollLineId",
                table: "PayrollAttendanceCorrection",
                columns: new[] { "AttendanceCorrectionId", "PayrollLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollAttendanceCorrection_PayrollLineId",
                table: "PayrollAttendanceCorrection",
                column: "PayrollLineId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PayrollAttendanceCorrection");

            migrationBuilder.DropTable(
                name: "AttendanceCorrection");

            migrationBuilder.DropColumn(
                name: "OvertimeRate",
                table: "PayrollLine");
        }
    }
}


