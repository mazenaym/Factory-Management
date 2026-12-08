using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class TreasuryAndBankReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PaidFromAccountId",
                table: "WorkerAdvance",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PaidDate",
                table: "Payroll",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaidFromAccountId",
                table: "Payroll",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CashAccountId",
                table: "Payment",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaidFromAccountId",
                table: "Expense",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CashAccount",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AccountReference = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    AllowNegative = table.Column<bool>(type: "bit", nullable: false),
                    IsDefaultForCash = table.Column<bool>(type: "bit", nullable: false),
                    IsDefaultForBank = table.Column<bool>(type: "bit", nullable: false),
                    CurrentBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashAccount", x => x.Id);
                    table.CheckConstraint("CK_CashAccount_Defaults", "([IsDefaultForCash]=0 OR [Type]=1) AND ([IsDefaultForBank]=0 OR [Type]=2)");
                    table.CheckConstraint("CK_CashAccount_Name", "LEN(LTRIM(RTRIM([Name])))>0");
                    table.CheckConstraint("CK_CashAccount_Type", "[Type] IN (1,2)");
                });

            migrationBuilder.CreateTable(
                name: "BankReconciliation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CashAccountId = table.Column<int>(type: "int", nullable: false),
                    StatementDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StatementEndingBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    DifferenceReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    FinalDifference = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankReconciliation", x => x.Id);
                    table.CheckConstraint("CK_BankReconciliation_Final", "[Status]=1 OR [FinalDifference]=0 OR LEN(LTRIM(RTRIM([DifferenceReason])))>0");
                    table.CheckConstraint("CK_BankReconciliation_Status", "[Status] IN (1,2)");
                    table.ForeignKey(
                        name: "FK_BankReconciliation_CashAccount_CashAccountId",
                        column: x => x.CashAccountId,
                        principalTable: "CashAccount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CashTransfer",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    FromAccountId = table.Column<int>(type: "int", nullable: false),
                    ToAccountId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Cancelled = table.Column<bool>(type: "bit", nullable: false),
                    CancellationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashTransfer", x => x.Id);
                    table.CheckConstraint("CK_CashTransfer_Accounts", "[FromAccountId]<>[ToAccountId]");
                    table.CheckConstraint("CK_CashTransfer_Amount", "[Amount]>0");
                    table.ForeignKey(
                        name: "FK_CashTransfer_CashAccount_FromAccountId",
                        column: x => x.FromAccountId,
                        principalTable: "CashAccount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransfer_CashAccount_ToAccountId",
                        column: x => x.ToAccountId,
                        principalTable: "CashAccount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CashTransaction",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CashAccountId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PaymentId = table.Column<int>(type: "int", nullable: true),
                    ExpenseId = table.Column<int>(type: "int", nullable: true),
                    PayrollId = table.Column<int>(type: "int", nullable: true),
                    WorkerAdvanceId = table.Column<int>(type: "int", nullable: true),
                    TransferId = table.Column<int>(type: "int", nullable: true),
                    ChequeId = table.Column<int>(type: "int", nullable: true),
                    ReversalOfTransactionId = table.Column<int>(type: "int", nullable: true),
                    ReconciliationId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashTransaction", x => x.Id);
                    table.CheckConstraint("CK_CashTransaction_Amount", "[Amount]<>0");
                    table.CheckConstraint("CK_CashTransaction_Kind", "[Kind] BETWEEN 1 AND 11");
                    table.CheckConstraint("CK_CashTransaction_Reversal", "([Kind]=10 AND [ReversalOfTransactionId] IS NOT NULL) OR ([Kind]<>10 AND [ReversalOfTransactionId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_CashTransaction_BankReconciliation_ReconciliationId",
                        column: x => x.ReconciliationId,
                        principalTable: "BankReconciliation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_CashAccount_CashAccountId",
                        column: x => x.CashAccountId,
                        principalTable: "CashAccount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_CashTransaction_ReversalOfTransactionId",
                        column: x => x.ReversalOfTransactionId,
                        principalTable: "CashTransaction",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_CashTransfer_TransferId",
                        column: x => x.TransferId,
                        principalTable: "CashTransfer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_Cheque_ChequeId",
                        column: x => x.ChequeId,
                        principalTable: "Cheque",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_Expense_ExpenseId",
                        column: x => x.ExpenseId,
                        principalTable: "Expense",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_Payment_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "Payment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_Payroll_PayrollId",
                        column: x => x.PayrollId,
                        principalTable: "Payroll",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashTransaction_WorkerAdvance_WorkerAdvanceId",
                        column: x => x.WorkerAdvanceId,
                        principalTable: "WorkerAdvance",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkerAdvance_PaidFromAccountId",
                table: "WorkerAdvance",
                column: "PaidFromAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Payroll_PaidFromAccountId",
                table: "Payroll",
                column: "PaidFromAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Payment_CashAccountId",
                table: "Payment",
                column: "CashAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Expense_PaidFromAccountId",
                table: "Expense",
                column: "PaidFromAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_CashAccountId_StatementDate",
                table: "BankReconciliation",
                columns: new[] { "CashAccountId", "StatementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliation_OneDraft",
                table: "BankReconciliation",
                column: "CashAccountId",
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_IsDefaultForBank",
                table: "CashAccount",
                column: "IsDefaultForBank",
                unique: true,
                filter: "[IsDefaultForBank] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_IsDefaultForCash",
                table: "CashAccount",
                column: "IsDefaultForCash",
                unique: true,
                filter: "[IsDefaultForCash] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_Name",
                table: "CashAccount",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_CashAccountId_Date",
                table: "CashTransaction",
                columns: new[] { "CashAccountId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_ChequeId",
                table: "CashTransaction",
                column: "ChequeId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_ExpenseId",
                table: "CashTransaction",
                column: "ExpenseId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_PaymentId",
                table: "CashTransaction",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_PayrollId",
                table: "CashTransaction",
                column: "PayrollId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_ReconciliationId",
                table: "CashTransaction",
                column: "ReconciliationId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_ReversalOfTransactionId",
                table: "CashTransaction",
                column: "ReversalOfTransactionId",
                unique: true,
                filter: "[ReversalOfTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_TransferId",
                table: "CashTransaction",
                column: "TransferId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransaction_WorkerAdvanceId",
                table: "CashTransaction",
                column: "WorkerAdvanceId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransfer_FromAccountId",
                table: "CashTransfer",
                column: "FromAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashTransfer_Number",
                table: "CashTransfer",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashTransfer_RequestKey",
                table: "CashTransfer",
                column: "RequestKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashTransfer_ToAccountId",
                table: "CashTransfer",
                column: "ToAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_Expense_CashAccount_PaidFromAccountId",
                table: "Expense",
                column: "PaidFromAccountId",
                principalTable: "CashAccount",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Payment_CashAccount_CashAccountId",
                table: "Payment",
                column: "CashAccountId",
                principalTable: "CashAccount",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Payroll_CashAccount_PaidFromAccountId",
                table: "Payroll",
                column: "PaidFromAccountId",
                principalTable: "CashAccount",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkerAdvance_CashAccount_PaidFromAccountId",
                table: "WorkerAdvance",
                column: "PaidFromAccountId",
                principalTable: "CashAccount",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Default accounts. Overdraft allowed because history has no opening balance yet.
            migrationBuilder.Sql(@"
INSERT INTO [CashAccount] ([Name],[Type],[BankName],[AccountReference],[IsActive],[AllowNegative],[IsDefaultForCash],[IsDefaultForBank],[CurrentBalance],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
VALUES (N'الخزنة الرئيسية',1,N'',N'',1,1,1,0,0,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration'),
       (N'البنك الرئيسي',2,N'',N'',1,1,0,1,0,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration');");

            // Backfill one movement per historical money event. Legacy rows are not updated (their rowversion and
            // evidence stay intact); the account is recorded on the movement. No opening balance is invented.
            migrationBuilder.Sql(@"
DECLARE @cash int = (SELECT [Id] FROM [CashAccount] WHERE [IsDefaultForCash] = 1);
DECLARE @bank int = (SELECT [Id] FROM [CashAccount] WHERE [IsDefaultForBank] = 1);
DECLARE @now datetime2 = SYSUTCDATETIME();

INSERT INTO [CashTransaction] ([CashAccountId],[Date],[Amount],[Kind],[Description],[PaymentId],[ChequeId],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT CASE WHEN p.[Method] IN (1,3) THEN @bank ELSE @cash END, p.[Date],
       CASE WHEN pa.[Kind] = 1 THEN p.[Amount] ELSE -p.[Amount] END,
       CASE WHEN c.[Id] IS NOT NULL THEN 9 WHEN pa.[Kind] = 1 THEN 2 ELSE 3 END,
       LEFT(N'ترحيل: ' + CASE WHEN c.[Id] IS NOT NULL THEN N'صرف شيك ' + c.[Number] + N' — ' WHEN pa.[Kind] = 1 THEN N'تحصيل من ' ELSE N'سداد إلى ' END + pa.[Name], 500),
       p.[Id], c.[Id], @now, N'migration', @now, N'migration'
FROM [Payment] p JOIN [Parties] pa ON pa.[Id] = p.[PartyId] LEFT JOIN [Cheque] c ON c.[PaymentId] = p.[Id]
WHERE p.[Cancelled] = 0;

INSERT INTO [CashTransaction] ([CashAccountId],[Date],[Amount],[Kind],[Description],[ExpenseId],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT CASE WHEN e.[Method] = 1 THEN @bank ELSE @cash END, e.[Date], -e.[Amount], 4, LEFT(N'ترحيل: مصروف: ' + e.[Description], 500), e.[Id], @now, N'migration', @now, N'migration'
FROM [Expense] e WHERE e.[Amount] > 0 AND NOT EXISTS (SELECT 1 FROM [FinancialCorrection] f WHERE f.[ExpenseId] = e.[Id]);

INSERT INTO [CashTransaction] ([CashAccountId],[Date],[Amount],[Kind],[Description],[WorkerAdvanceId],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT @cash, a.[Date], -a.[Amount], 6, LEFT(N'ترحيل: سلفة ' + w.[Name], 500), a.[Id], @now, N'migration', @now, N'migration'
FROM [WorkerAdvance] a JOIN [Worker] w ON w.[Id] = a.[WorkerId]
WHERE NOT EXISTS (SELECT 1 FROM [FinancialCorrection] f WHERE f.[WorkerAdvanceId] = a.[Id]);

INSERT INTO [CashTransaction] ([CashAccountId],[Date],[Amount],[Kind],[Description],[PayrollId],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT @cash, p.[End], -t.[Net], 5, LEFT(N'ترحيل: صرف أجور ' + p.[Number], 500), p.[Id], @now, N'migration', @now, N'migration'
FROM [Payroll] p CROSS APPLY (SELECT SUM(l.[Net]) AS [Net] FROM [PayrollLine] l WHERE l.[PayrollId] = p.[Id]) t
WHERE p.[Status] = 2 AND ISNULL(t.[Net], 0) <> 0;

UPDATE a SET [CurrentBalance] = ISNULL((SELECT SUM(t.[Amount]) FROM [CashTransaction] t WHERE t.[CashAccountId] = a.[Id]), 0) FROM [CashAccount] a;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Downgrade only when every treasury row can be rebuilt by the backfill above; otherwise refuse.
            migrationBuilder.Sql(@"
DECLARE @cash int = (SELECT [Id] FROM [CashAccount] WHERE [IsDefaultForCash] = 1);
DECLARE @bank int = (SELECT [Id] FROM [CashAccount] WHERE [IsDefaultForBank] = 1);
IF (SELECT COUNT(*) FROM [CashAccount]) > 2
   OR EXISTS (SELECT 1 FROM [CashAccount] WHERE [IsActive] = 0 OR [AllowNegative] = 0 OR [AccountReference] <> N'' OR [BankName] <> N'')
   OR EXISTS (SELECT 1 FROM [CashTransfer]) OR EXISTS (SELECT 1 FROM [BankReconciliation])
   OR EXISTS (SELECT 1 FROM [CashTransaction] WHERE [Kind] IN (1,7,8,10,11) OR [ReconciliationId] IS NOT NULL)
   OR EXISTS (SELECT 1 FROM [CashTransaction] t JOIN [Payment] p ON p.[Id] = t.[PaymentId] WHERE t.[CashAccountId] <> CASE WHEN p.[Method] IN (1,3) THEN @bank ELSE @cash END)
   OR EXISTS (SELECT 1 FROM [CashTransaction] t JOIN [Expense] e ON e.[Id] = t.[ExpenseId] WHERE t.[CashAccountId] <> CASE WHEN e.[Method] = 1 THEN @bank ELSE @cash END)
   OR EXISTS (SELECT 1 FROM [CashTransaction] WHERE ([WorkerAdvanceId] IS NOT NULL OR [PayrollId] IS NOT NULL) AND [CashAccountId] <> @cash)
    THROW 51060, N'Cannot discard treasury data (opening balances, transfers, reversals, reconciliations, extra accounts or chosen accounts). Restore a backup instead.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_Expense_CashAccount_PaidFromAccountId",
                table: "Expense");

            migrationBuilder.DropForeignKey(
                name: "FK_Payment_CashAccount_CashAccountId",
                table: "Payment");

            migrationBuilder.DropForeignKey(
                name: "FK_Payroll_CashAccount_PaidFromAccountId",
                table: "Payroll");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkerAdvance_CashAccount_PaidFromAccountId",
                table: "WorkerAdvance");

            migrationBuilder.DropTable(
                name: "CashTransaction");

            migrationBuilder.DropTable(
                name: "BankReconciliation");

            migrationBuilder.DropTable(
                name: "CashTransfer");

            migrationBuilder.DropTable(
                name: "CashAccount");

            migrationBuilder.DropIndex(
                name: "IX_WorkerAdvance_PaidFromAccountId",
                table: "WorkerAdvance");

            migrationBuilder.DropIndex(
                name: "IX_Payroll_PaidFromAccountId",
                table: "Payroll");

            migrationBuilder.DropIndex(
                name: "IX_Payment_CashAccountId",
                table: "Payment");

            migrationBuilder.DropIndex(
                name: "IX_Expense_PaidFromAccountId",
                table: "Expense");

            migrationBuilder.DropColumn(
                name: "PaidFromAccountId",
                table: "WorkerAdvance");

            migrationBuilder.DropColumn(
                name: "PaidDate",
                table: "Payroll");

            migrationBuilder.DropColumn(
                name: "PaidFromAccountId",
                table: "Payroll");

            migrationBuilder.DropColumn(
                name: "CashAccountId",
                table: "Payment");

            migrationBuilder.DropColumn(
                name: "PaidFromAccountId",
                table: "Expense");
        }
    }
}
