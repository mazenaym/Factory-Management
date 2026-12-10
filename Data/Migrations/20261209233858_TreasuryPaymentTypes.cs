using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class TreasuryPaymentTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---- schema (all additive; existing rows keep their meaning) ----
            migrationBuilder.AddColumn<decimal>(name: "DailyLimit", table: "CashAccount", type: "decimal(18,2)", precision: 18, scale: 2, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "FeePercent", table: "CashAccount", type: "decimal(18,2)", precision: 18, scale: 2, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "FixedFee", table: "CashAccount", type: "decimal(18,2)", precision: 18, scale: 2, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "MonthlyLimit", table: "CashAccount", type: "decimal(18,2)", precision: 18, scale: 2, nullable: true);
            migrationBuilder.AddColumn<bool>(name: "IsDefaultForInstaPay", table: "CashAccount", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<bool>(name: "IsDefaultForVodafoneCash", table: "CashAccount", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<string>(name: "ProviderName", table: "CashAccount", type: "nvarchar(150)", maxLength: 150, nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<int>(name: "ParentTransactionId", table: "CashTransaction", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "BankFeesAccountId", table: "AccountingSettings", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(name: "InstaPayParentAccountId", table: "AccountingSettings", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(name: "MobileWalletsParentAccountId", table: "AccountingSettings", type: "int", nullable: false, defaultValue: 0);

            // ---- GL mapping: parents for mobile wallets / InstaPay and the service-fee expense (existing bank-fees account 6207) ----
            // No journal entry is posted: only chart rows and settings are created / linked, so every GL balance is unchanged.
            migrationBuilder.Sql(@"
INSERT INTO [Account] ([Code],[NameAr],[Type],[ParentId],[IsPosting],[IsActive],[IsSystem],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT N'1108', N'المحافظ الإلكترونية (فودافون كاش)', 1, (SELECT [Id] FROM [Account] WHERE [Code] = N'11'), 0, 1, 1, SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system'
WHERE NOT EXISTS (SELECT 1 FROM [Account] WHERE [Code] = N'1108');
INSERT INTO [Account] ([Code],[NameAr],[Type],[ParentId],[IsPosting],[IsActive],[IsSystem],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT N'1109', N'حسابات إنستا باي', 1, (SELECT [Id] FROM [Account] WHERE [Code] = N'11'), 0, 1, 1, SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system'
WHERE NOT EXISTS (SELECT 1 FROM [Account] WHERE [Code] = N'1109');
UPDATE [AccountingSettings] SET
    [MobileWalletsParentAccountId] = (SELECT [Id] FROM [Account] WHERE [Code] = N'1108'),
    [InstaPayParentAccountId] = (SELECT [Id] FROM [Account] WHERE [Code] = N'1109'),
    [BankFeesAccountId] = COALESCE((SELECT [Id] FROM [Account] WHERE [Code] = N'6207'), [PeriodOperatingExpenseAccountId]);
-- Existing treasury accounts that somehow have no GL account get one now (cash / bank only exist before this migration).
SELECT c.[Id], LEFT(c.[Name], 200) AS [Name], CASE WHEN c.[Type] = 1 THEN N'1101' ELSE N'1102' END AS [Parent],
    (SELECT COUNT(*) FROM [Account] a WHERE a.[ParentId] = (SELECT [Id] FROM [Account] WHERE [Code] = CASE WHEN c.[Type] = 1 THEN N'1101' ELSE N'1102' END)) + ROW_NUMBER() OVER (PARTITION BY c.[Type] ORDER BY c.[Id]) AS [Seq]
INTO #unlinked FROM [CashAccount] c WHERE c.[LinkedAccountId] IS NULL;
INSERT INTO [Account] ([Code],[NameAr],[Type],[ParentId],[IsPosting],[IsActive],[IsSystem],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT x.[Parent] + RIGHT(N'000' + CAST(x.[Seq] AS nvarchar(10)), 3), x.[Name], 1, p.[Id], 1, 1, 1, SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system'
FROM #unlinked x JOIN [Account] p ON p.[Code] = x.[Parent];
UPDATE c SET [LinkedAccountId] = a.[Id] FROM [CashAccount] c JOIN #unlinked x ON x.[Id] = c.[Id] JOIN [Account] a ON a.[Code] = x.[Parent] + RIGHT(N'000' + CAST(x.[Seq] AS nvarchar(10)), 3);
DROP TABLE #unlinked;");

            migrationBuilder.CreateIndex(name: "IX_AccountingSettings_BankFeesAccountId", table: "AccountingSettings", column: "BankFeesAccountId");
            migrationBuilder.CreateIndex(name: "IX_AccountingSettings_InstaPayParentAccountId", table: "AccountingSettings", column: "InstaPayParentAccountId");
            migrationBuilder.CreateIndex(name: "IX_AccountingSettings_MobileWalletsParentAccountId", table: "AccountingSettings", column: "MobileWalletsParentAccountId");
            migrationBuilder.AddForeignKey(name: "FK_AccountingSettings_Account_BankFeesAccountId", table: "AccountingSettings", column: "BankFeesAccountId", principalTable: "Account", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_AccountingSettings_Account_InstaPayParentAccountId", table: "AccountingSettings", column: "InstaPayParentAccountId", principalTable: "Account", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_AccountingSettings_Account_MobileWalletsParentAccountId", table: "AccountingSettings", column: "MobileWalletsParentAccountId", principalTable: "Account", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_CashAccount_IsDefaultForInstaPay", table: "CashAccount", column: "IsDefaultForInstaPay", unique: true, filter: "[IsDefaultForInstaPay] = 1");
            migrationBuilder.CreateIndex(name: "IX_CashAccount_IsDefaultForVodafoneCash", table: "CashAccount", column: "IsDefaultForVodafoneCash", unique: true, filter: "[IsDefaultForVodafoneCash] = 1");
            migrationBuilder.CreateIndex(name: "IX_CashTransaction_ParentTransactionId", table: "CashTransaction", column: "ParentTransactionId", filter: "[ParentTransactionId] IS NOT NULL");
            migrationBuilder.CreateIndex(name: "IX_CashTransaction_Date_Id", table: "CashTransaction", columns: new[] { "Date", "Id" });
            migrationBuilder.AddForeignKey(name: "FK_CashTransaction_CashTransaction_ParentTransactionId", table: "CashTransaction", column: "ParentTransactionId", principalTable: "CashTransaction", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            // ---- constraints: widen the enums (appended values only) and guard the new columns ----
            migrationBuilder.DropCheckConstraint(name: "CK_CashAccount_Type", table: "CashAccount");
            migrationBuilder.AddCheckConstraint(name: "CK_CashAccount_Type", table: "CashAccount", sql: "[Type] IN (1,2,3,4)");
            migrationBuilder.DropCheckConstraint(name: "CK_CashAccount_Defaults", table: "CashAccount");
            migrationBuilder.AddCheckConstraint(name: "CK_CashAccount_Defaults", table: "CashAccount", sql: "([IsDefaultForCash]=0 OR [Type]=1) AND ([IsDefaultForBank]=0 OR [Type]=2) AND ([IsDefaultForVodafoneCash]=0 OR [Type]=3) AND ([IsDefaultForInstaPay]=0 OR [Type]=4)");
            migrationBuilder.AddCheckConstraint(name: "CK_CashAccount_Fees", table: "CashAccount", sql: "([FeePercent] IS NULL OR ([FeePercent]>=0 AND [FeePercent]<=100)) AND ([FixedFee] IS NULL OR [FixedFee]>=0) AND ([DailyLimit] IS NULL OR [DailyLimit]>0) AND ([MonthlyLimit] IS NULL OR [MonthlyLimit]>0) AND ([Type]<>1 OR ([FeePercent] IS NULL AND [FixedFee] IS NULL))");
            migrationBuilder.DropCheckConstraint(name: "CK_CashTransaction_Kind", table: "CashTransaction");
            migrationBuilder.AddCheckConstraint(name: "CK_CashTransaction_Kind", table: "CashTransaction", sql: "[Kind] BETWEEN 1 AND 13");
            migrationBuilder.AddCheckConstraint(name: "CK_CashTransaction_Fee", table: "CashTransaction", sql: "([Kind]=13 AND [ParentTransactionId] IS NOT NULL AND [Amount]<0) OR ([Kind]<>13 AND [ParentTransactionId] IS NULL)");
            migrationBuilder.DropCheckConstraint(name: "CK_JournalEntry_SourceType", table: "JournalEntry");
            migrationBuilder.AddCheckConstraint(name: "CK_JournalEntry_SourceType", table: "JournalEntry", sql: "[SourceType] BETWEEN 1 AND 22");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse while anything of TASK-059 holds data: accounts of the new types, fee movements or movements / entries of the new kinds.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [CashAccount] WHERE [Type] IN (3,4))
   OR EXISTS (SELECT 1 FROM [CashTransaction] WHERE [Kind] = 13 OR [ParentTransactionId] IS NOT NULL)
   OR EXISTS (SELECT 1 FROM [JournalEntry] WHERE [SourceType] = 22 OR ([SourceType] = 17 AND [OriginalSourceType] = 22))
   OR EXISTS (SELECT 1 FROM [Payment] WHERE [Method] IN (4,5)) OR EXISTS (SELECT 1 FROM [Expense] WHERE [Method] IN (4,5))
   OR EXISTS (SELECT 1 FROM [CashAccount] WHERE [FeePercent] IS NOT NULL OR [FixedFee] IS NOT NULL OR [DailyLimit] IS NOT NULL OR [MonthlyLimit] IS NOT NULL OR [ProviderName] <> N'')
    THROW 51062, N'Cannot discard payment types: accounts of type Vodafone Cash / InstaPay, fee movements, fee settings or limits exist. Restore a backup instead.', 1;");

            migrationBuilder.DropForeignKey(name: "FK_AccountingSettings_Account_BankFeesAccountId", table: "AccountingSettings");
            migrationBuilder.DropForeignKey(name: "FK_AccountingSettings_Account_InstaPayParentAccountId", table: "AccountingSettings");
            migrationBuilder.DropForeignKey(name: "FK_AccountingSettings_Account_MobileWalletsParentAccountId", table: "AccountingSettings");
            migrationBuilder.DropForeignKey(name: "FK_CashTransaction_CashTransaction_ParentTransactionId", table: "CashTransaction");
            migrationBuilder.DropIndex(name: "IX_AccountingSettings_BankFeesAccountId", table: "AccountingSettings");
            migrationBuilder.DropIndex(name: "IX_AccountingSettings_InstaPayParentAccountId", table: "AccountingSettings");
            migrationBuilder.DropIndex(name: "IX_AccountingSettings_MobileWalletsParentAccountId", table: "AccountingSettings");
            migrationBuilder.DropIndex(name: "IX_CashAccount_IsDefaultForInstaPay", table: "CashAccount");
            migrationBuilder.DropIndex(name: "IX_CashAccount_IsDefaultForVodafoneCash", table: "CashAccount");
            migrationBuilder.DropIndex(name: "IX_CashTransaction_ParentTransactionId", table: "CashTransaction");
            migrationBuilder.DropIndex(name: "IX_CashTransaction_Date_Id", table: "CashTransaction");
            migrationBuilder.DropCheckConstraint(name: "CK_CashAccount_Fees", table: "CashAccount");
            migrationBuilder.DropCheckConstraint(name: "CK_CashTransaction_Fee", table: "CashTransaction");

            migrationBuilder.DropCheckConstraint(name: "CK_CashAccount_Type", table: "CashAccount");
            migrationBuilder.AddCheckConstraint(name: "CK_CashAccount_Type", table: "CashAccount", sql: "[Type] IN (1,2)");
            migrationBuilder.DropCheckConstraint(name: "CK_CashAccount_Defaults", table: "CashAccount");
            migrationBuilder.AddCheckConstraint(name: "CK_CashAccount_Defaults", table: "CashAccount", sql: "([IsDefaultForCash]=0 OR [Type]=1) AND ([IsDefaultForBank]=0 OR [Type]=2)");
            migrationBuilder.DropCheckConstraint(name: "CK_CashTransaction_Kind", table: "CashTransaction");
            migrationBuilder.AddCheckConstraint(name: "CK_CashTransaction_Kind", table: "CashTransaction", sql: "[Kind] BETWEEN 1 AND 12");
            migrationBuilder.DropCheckConstraint(name: "CK_JournalEntry_SourceType", table: "JournalEntry");
            migrationBuilder.AddCheckConstraint(name: "CK_JournalEntry_SourceType", table: "JournalEntry", sql: "[SourceType] BETWEEN 1 AND 21");

            // The chart rows created for the new channels go away with their settings columns (nothing posts to them: guarded above).
            migrationBuilder.DropColumn(name: "BankFeesAccountId", table: "AccountingSettings");
            migrationBuilder.DropColumn(name: "InstaPayParentAccountId", table: "AccountingSettings");
            migrationBuilder.DropColumn(name: "MobileWalletsParentAccountId", table: "AccountingSettings");
            migrationBuilder.Sql("DELETE FROM [Account] WHERE [Code] IN (N'1108', N'1109') AND NOT EXISTS (SELECT 1 FROM [JournalLine] l WHERE l.[AccountId] = [Account].[Id]) AND NOT EXISTS (SELECT 1 FROM [Account] c WHERE c.[ParentId] = [Account].[Id]);");
            migrationBuilder.DropColumn(name: "ParentTransactionId", table: "CashTransaction");
            migrationBuilder.DropColumn(name: "DailyLimit", table: "CashAccount");
            migrationBuilder.DropColumn(name: "FeePercent", table: "CashAccount");
            migrationBuilder.DropColumn(name: "FixedFee", table: "CashAccount");
            migrationBuilder.DropColumn(name: "MonthlyLimit", table: "CashAccount");
            migrationBuilder.DropColumn(name: "IsDefaultForInstaPay", table: "CashAccount");
            migrationBuilder.DropColumn(name: "IsDefaultForVodafoneCash", table: "CashAccount");
            migrationBuilder.DropColumn(name: "ProviderName", table: "CashAccount");
        }
    }
}
