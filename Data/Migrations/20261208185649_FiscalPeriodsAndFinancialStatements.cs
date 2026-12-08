using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class FiscalPeriodsAndFinancialStatements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry");

            migrationBuilder.CreateTable(
                name: "FiscalYear",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ClosingEntryId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiscalYear", x => x.Id);
                    table.CheckConstraint("CK_FiscalYear_Closed", "([Status]=2 AND [ClosedAt] IS NOT NULL) OR ([Status]=1 AND [ClosingEntryId] IS NULL)");
                    table.CheckConstraint("CK_FiscalYear_Dates", "[EndDate]>[StartDate]");
                    table.CheckConstraint("CK_FiscalYear_Name", "LEN(LTRIM(RTRIM([Name])))>0");
                    table.CheckConstraint("CK_FiscalYear_Status", "[Status] IN (1,2)");
                    table.ForeignKey(
                        name: "FK_FiscalYear_JournalEntry_ClosingEntryId",
                        column: x => x.ClosingEntryId,
                        principalTable: "JournalEntry",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FiscalPeriod",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FiscalYearId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiscalPeriod", x => x.Id);
                    table.CheckConstraint("CK_FiscalPeriod_Closed", "[Status]=1 OR [ClosedAt] IS NOT NULL");
                    table.CheckConstraint("CK_FiscalPeriod_Dates", "[EndDate]>=[StartDate]");
                    table.CheckConstraint("CK_FiscalPeriod_Number", "[Number] BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_FiscalPeriod_Status", "[Status] IN (1,2,3)");
                    table.ForeignKey(
                        name: "FK_FiscalPeriod_FiscalYear_FiscalYearId",
                        column: x => x.FiscalYearId,
                        principalTable: "FiscalYear",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PeriodStatusLog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FiscalYearId = table.Column<int>(type: "int", nullable: false),
                    FiscalPeriodId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ToStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    JournalEntryId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodStatusLog", x => x.Id);
                    table.CheckConstraint("CK_PeriodStatusLog_Action", "[Action] BETWEEN 1 AND 7");
                    table.CheckConstraint("CK_PeriodStatusLog_Reason", "[Action] NOT IN (3,5,7) OR LEN(LTRIM(RTRIM([Reason])))>0");
                    table.ForeignKey(
                        name: "FK_PeriodStatusLog_FiscalPeriod_FiscalPeriodId",
                        column: x => x.FiscalPeriodId,
                        principalTable: "FiscalPeriod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodStatusLog_FiscalYear_FiscalYearId",
                        column: x => x.FiscalYearId,
                        principalTable: "FiscalYear",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodStatusLog_JournalEntry_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntry",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry",
                sql: "[SourceType] BETWEEN 1 AND 18");

            migrationBuilder.CreateIndex(
                name: "IX_FiscalPeriod_EndDate",
                table: "FiscalPeriod",
                column: "EndDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalPeriod_FiscalYearId_Number",
                table: "FiscalPeriod",
                columns: new[] { "FiscalYearId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalPeriod_StartDate",
                table: "FiscalPeriod",
                column: "StartDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYear_ClosingEntryId",
                table: "FiscalYear",
                column: "ClosingEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYear_EndDate",
                table: "FiscalYear",
                column: "EndDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYear_Name",
                table: "FiscalYear",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiscalYear_StartDate",
                table: "FiscalYear",
                column: "StartDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PeriodStatusLog_FiscalPeriodId",
                table: "PeriodStatusLog",
                column: "FiscalPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodStatusLog_FiscalYearId_Id",
                table: "PeriodStatusLog",
                columns: new[] { "FiscalYearId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodStatusLog_JournalEntryId",
                table: "PeriodStatusLog",
                column: "JournalEntryId");

            // Accounting already activated (TASK-051 cutover): seed the fiscal year of the cutover date and every
            // following calendar year up to today (Cairo) or the latest journal date, with 12 open monthly periods each.
            migrationBuilder.Sql(@"
DECLARE @activated date = (SELECT [ActivatedOn] FROM [AccountingSettings] WHERE [Id] = 1);
IF @activated IS NOT NULL
BEGIN
    DECLARE @today date = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Egypt Standard Time' AS date);
    DECLARE @last int = (SELECT MAX(y) FROM (VALUES (YEAR(@today)), (YEAR(@activated)), (ISNULL((SELECT YEAR(MAX([Date])) FROM [JournalEntry]), 0))) v(y));
    DECLARE @year int = YEAR(@activated);
    DECLARE @yearId int, @m int;
    WHILE @year <= @last
    BEGIN
        INSERT INTO [FiscalYear] ([Name],[StartDate],[EndDate],[Status],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
        VALUES (CAST(@year AS nvarchar(4)), DATEFROMPARTS(@year, 1, 1), DATEFROMPARTS(@year, 12, 31), 1, SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system');
        SET @yearId = SCOPE_IDENTITY();
        SET @m = 1;
        WHILE @m <= 12
        BEGIN
            INSERT INTO [FiscalPeriod] ([FiscalYearId],[Number],[Name],[StartDate],[EndDate],[Status],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
            VALUES (@yearId, @m, CAST(@year AS nvarchar(4)) + N'/' + RIGHT(N'0' + CAST(@m AS nvarchar(2)), 2), DATEFROMPARTS(@year, @m, 1), EOMONTH(DATEFROMPARTS(@year, @m, 1)), 1, SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system');
            SET @m += 1;
        END
        INSERT INTO [PeriodStatusLog] ([FiscalYearId],[Action],[FromStatus],[ToStatus],[Reason],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
        VALUES (@yearId, 1, N'', N'Open', N'إنشاء تلقائي عند الترقية (سنة تاريخ تفعيل المحاسبة وما بعدها)', SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system');
        SET @year += 1;
    END
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Generated open years can be dropped; closing work (closed/locked periods, a closed year, a year-closing
            // entry or its reversal, or any status change beyond creation) would be lost, so the downgrade refuses.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [FiscalPeriod] WHERE [Status] <> 1) OR EXISTS (SELECT 1 FROM [FiscalYear] WHERE [Status] <> 1)
   OR EXISTS (SELECT 1 FROM [PeriodStatusLog] WHERE [Action] <> 1)
   OR EXISTS (SELECT 1 FROM [JournalEntry] WHERE [SourceType] = 18 OR [OriginalSourceType] = 18)
    THROW 51062, N'Cannot discard fiscal periods: periods were closed or a year-end closing was posted. Restore a backup instead.', 1;");

            migrationBuilder.DropTable(
                name: "PeriodStatusLog");

            migrationBuilder.DropTable(
                name: "FiscalPeriod");

            migrationBuilder.DropTable(
                name: "FiscalYear");

            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry");

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry",
                sql: "[SourceType] BETWEEN 1 AND 17");
        }
    }
}
