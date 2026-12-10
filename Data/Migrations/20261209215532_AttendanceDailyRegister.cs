using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    // Recreated TASK-057 migration (the original file was lost): Worker.JobTitle/Shift and Attendance.LateMinutes/Deduction/Shift were in the model and snapshot
    // (TASK-057) but no migration created the columns, so a database built by Migrate() failed with "Invalid column name".
    // The guards make it safe on databases that already have the columns.
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261209215532_AttendanceDailyRegister")]
    public partial class AttendanceDailyRegister : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            Add(migrationBuilder, "Worker", "JobTitle", "nvarchar(max) NOT NULL DEFAULT N''");
            Add(migrationBuilder, "Worker", "Shift", "nvarchar(max) NOT NULL DEFAULT N''");
            Add(migrationBuilder, "Attendance", "LateMinutes", "int NOT NULL DEFAULT 0");
            Add(migrationBuilder, "Attendance", "Deduction", "decimal(18,2) NOT NULL DEFAULT 0");
            Add(migrationBuilder, "Attendance", "Shift", "nvarchar(max) NOT NULL DEFAULT N''");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, column) in new[] { ("Worker", "JobTitle"), ("Worker", "Shift"), ("Attendance", "LateMinutes"), ("Attendance", "Deduction"), ("Attendance", "Shift") })
                migrationBuilder.Sql($@"IF COL_LENGTH('{table}', '{column}') IS NOT NULL
BEGIN
    DECLARE @df nvarchar(128) = (SELECT d.name FROM sys.default_constraints d JOIN sys.columns c ON c.default_object_id = d.object_id WHERE d.parent_object_id = OBJECT_ID('{table}') AND c.name = '{column}');
    IF @df IS NOT NULL EXEC('ALTER TABLE [{table}] DROP CONSTRAINT [' + @df + ']');
    ALTER TABLE [{table}] DROP COLUMN [{column}];
END");
        }

        private static void Add(MigrationBuilder b, string table, string column, string definition) =>
            b.Sql($"IF COL_LENGTH('{table}', '{column}') IS NULL ALTER TABLE [{table}] ADD [{column}] {definition};");
    }
}
