using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountingGeneralLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LinkedAccountId",
                table: "CashAccount",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Account",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    IsPosting = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Account", x => x.Id);
                    table.CheckConstraint("CK_Account_Code", "LEN(LTRIM(RTRIM([Code])))>0 AND [Code] NOT LIKE N'%[^0-9]%'");
                    table.CheckConstraint("CK_Account_Name", "LEN(LTRIM(RTRIM([NameAr])))>0");
                    table.CheckConstraint("CK_Account_Type", "[Type] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_Account_Account_ParentId",
                        column: x => x.ParentId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JournalEntry",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SourceType = table.Column<int>(type: "int", nullable: false),
                    OriginalSourceType = table.Column<int>(type: "int", nullable: true),
                    SourceId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReversalOfEntryId = table.Column<int>(type: "int", nullable: true),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReversalReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalEntry", x => x.Id);
                    table.CheckConstraint("CK_JournalEntry_Description", "LEN(LTRIM(RTRIM([Description])))>0");
                    table.CheckConstraint("CK_JournalEntry_Reversal", "([SourceType]=17 AND [OriginalSourceType] IS NOT NULL AND [Status]=1) OR ([SourceType]<>17 AND [OriginalSourceType] IS NULL AND [ReversalOfEntryId] IS NULL)");
                    table.CheckConstraint("CK_JournalEntry_SourceType", "[SourceType] BETWEEN 1 AND 17");
                    table.CheckConstraint("CK_JournalEntry_Status", "[Status] IN (1,2)");
                    table.ForeignKey(
                        name: "FK_JournalEntry_JournalEntry_ReversalOfEntryId",
                        column: x => x.ReversalOfEntryId,
                        principalTable: "JournalEntry",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExpenseCategoryAccount",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseCategoryId = table.Column<int>(type: "int", nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseCategoryAccount", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpenseCategoryAccount_Account_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpenseCategoryAccount_ExpenseCategory_ExpenseCategoryId",
                        column: x => x.ExpenseCategoryId,
                        principalTable: "ExpenseCategory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccountingSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivatedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    OpeningEntryId = table.Column<int>(type: "int", nullable: true),
                    CashParentAccountId = table.Column<int>(type: "int", nullable: false),
                    BankParentAccountId = table.Column<int>(type: "int", nullable: false),
                    ReceivablesAccountId = table.Column<int>(type: "int", nullable: false),
                    PayablesAccountId = table.Column<int>(type: "int", nullable: false),
                    InventoryAccountId = table.Column<int>(type: "int", nullable: false),
                    CogsAccountId = table.Column<int>(type: "int", nullable: false),
                    SalesRevenueAccountId = table.Column<int>(type: "int", nullable: false),
                    SalesReturnsAccountId = table.Column<int>(type: "int", nullable: false),
                    SalesDiscountsAccountId = table.Column<int>(type: "int", nullable: false),
                    PurchaseReturnsAccountId = table.Column<int>(type: "int", nullable: false),
                    PurchaseDiscountsAccountId = table.Column<int>(type: "int", nullable: false),
                    SalariesExpenseAccountId = table.Column<int>(type: "int", nullable: false),
                    OvertimeExpenseAccountId = table.Column<int>(type: "int", nullable: false),
                    SalariesPayableAccountId = table.Column<int>(type: "int", nullable: false),
                    EmployeeAdvancesAccountId = table.Column<int>(type: "int", nullable: false),
                    DirectProductionClearingAccountId = table.Column<int>(type: "int", nullable: false),
                    ProductionOverheadAccountId = table.Column<int>(type: "int", nullable: false),
                    PeriodOperatingExpenseAccountId = table.Column<int>(type: "int", nullable: false),
                    InventoryLossAccountId = table.Column<int>(type: "int", nullable: false),
                    InventoryGainAccountId = table.Column<int>(type: "int", nullable: false),
                    OpeningEquityAccountId = table.Column<int>(type: "int", nullable: false),
                    RetainedEarningsAccountId = table.Column<int>(type: "int", nullable: false),
                    ChequesInHandAccountId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountingSettings", x => x.Id);
                    table.CheckConstraint("CK_AccountingSettings_Single", "[Id]=1");
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_BankParentAccountId",
                        column: x => x.BankParentAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_CashParentAccountId",
                        column: x => x.CashParentAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_ChequesInHandAccountId",
                        column: x => x.ChequesInHandAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_CogsAccountId",
                        column: x => x.CogsAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_DirectProductionClearingAccountId",
                        column: x => x.DirectProductionClearingAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_EmployeeAdvancesAccountId",
                        column: x => x.EmployeeAdvancesAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_InventoryAccountId",
                        column: x => x.InventoryAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_InventoryGainAccountId",
                        column: x => x.InventoryGainAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_InventoryLossAccountId",
                        column: x => x.InventoryLossAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_OpeningEquityAccountId",
                        column: x => x.OpeningEquityAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_OvertimeExpenseAccountId",
                        column: x => x.OvertimeExpenseAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_PayablesAccountId",
                        column: x => x.PayablesAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_PeriodOperatingExpenseAccountId",
                        column: x => x.PeriodOperatingExpenseAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_ProductionOverheadAccountId",
                        column: x => x.ProductionOverheadAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_PurchaseDiscountsAccountId",
                        column: x => x.PurchaseDiscountsAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_PurchaseReturnsAccountId",
                        column: x => x.PurchaseReturnsAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_ReceivablesAccountId",
                        column: x => x.ReceivablesAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_RetainedEarningsAccountId",
                        column: x => x.RetainedEarningsAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_SalariesExpenseAccountId",
                        column: x => x.SalariesExpenseAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_SalariesPayableAccountId",
                        column: x => x.SalariesPayableAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_SalesDiscountsAccountId",
                        column: x => x.SalesDiscountsAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_SalesReturnsAccountId",
                        column: x => x.SalesReturnsAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_Account_SalesRevenueAccountId",
                        column: x => x.SalesRevenueAccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountingSettings_JournalEntry_OpeningEntryId",
                        column: x => x.OpeningEntryId,
                        principalTable: "JournalEntry",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JournalLine",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JournalEntryId = table.Column<int>(type: "int", nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Debit = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Credit = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PartyId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalLine", x => x.Id);
                    table.CheckConstraint("CK_JournalLine_OneSide", "([Debit]>0 AND [Credit]=0) OR ([Credit]>0 AND [Debit]=0)");
                    table.ForeignKey(
                        name: "FK_JournalLine_Account_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JournalLine_JournalEntry_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntry",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JournalLine_Parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "Parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_LinkedAccountId",
                table: "CashAccount",
                column: "LinkedAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Account_Code",
                table: "Account",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Account_ParentId",
                table: "Account",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_BankParentAccountId",
                table: "AccountingSettings",
                column: "BankParentAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_CashParentAccountId",
                table: "AccountingSettings",
                column: "CashParentAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_ChequesInHandAccountId",
                table: "AccountingSettings",
                column: "ChequesInHandAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_CogsAccountId",
                table: "AccountingSettings",
                column: "CogsAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_DirectProductionClearingAccountId",
                table: "AccountingSettings",
                column: "DirectProductionClearingAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_EmployeeAdvancesAccountId",
                table: "AccountingSettings",
                column: "EmployeeAdvancesAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_InventoryAccountId",
                table: "AccountingSettings",
                column: "InventoryAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_InventoryGainAccountId",
                table: "AccountingSettings",
                column: "InventoryGainAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_InventoryLossAccountId",
                table: "AccountingSettings",
                column: "InventoryLossAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_OpeningEntryId",
                table: "AccountingSettings",
                column: "OpeningEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_OpeningEquityAccountId",
                table: "AccountingSettings",
                column: "OpeningEquityAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_OvertimeExpenseAccountId",
                table: "AccountingSettings",
                column: "OvertimeExpenseAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_PayablesAccountId",
                table: "AccountingSettings",
                column: "PayablesAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_PeriodOperatingExpenseAccountId",
                table: "AccountingSettings",
                column: "PeriodOperatingExpenseAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_ProductionOverheadAccountId",
                table: "AccountingSettings",
                column: "ProductionOverheadAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_PurchaseDiscountsAccountId",
                table: "AccountingSettings",
                column: "PurchaseDiscountsAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_PurchaseReturnsAccountId",
                table: "AccountingSettings",
                column: "PurchaseReturnsAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_ReceivablesAccountId",
                table: "AccountingSettings",
                column: "ReceivablesAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_RetainedEarningsAccountId",
                table: "AccountingSettings",
                column: "RetainedEarningsAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_SalariesExpenseAccountId",
                table: "AccountingSettings",
                column: "SalariesExpenseAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_SalariesPayableAccountId",
                table: "AccountingSettings",
                column: "SalariesPayableAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_SalesDiscountsAccountId",
                table: "AccountingSettings",
                column: "SalesDiscountsAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_SalesReturnsAccountId",
                table: "AccountingSettings",
                column: "SalesReturnsAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingSettings_SalesRevenueAccountId",
                table: "AccountingSettings",
                column: "SalesRevenueAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCategoryAccount_AccountId",
                table: "ExpenseCategoryAccount",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCategoryAccount_ExpenseCategoryId",
                table: "ExpenseCategoryAccount",
                column: "ExpenseCategoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntry_Date",
                table: "JournalEntry",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntry_Number",
                table: "JournalEntry",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntry_RequestKey",
                table: "JournalEntry",
                column: "RequestKey",
                unique: true,
                filter: "[RequestKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntry_ReversalOfEntryId",
                table: "JournalEntry",
                column: "ReversalOfEntryId",
                unique: true,
                filter: "[ReversalOfEntryId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntry_ReversedSource",
                table: "JournalEntry",
                columns: new[] { "OriginalSourceType", "SourceId" },
                unique: true,
                filter: "[SourceType] = 17 AND [SourceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntry_Source",
                table: "JournalEntry",
                columns: new[] { "SourceType", "SourceId" },
                unique: true,
                filter: "[SourceId] IS NOT NULL AND [SourceType] <> 17");

            migrationBuilder.CreateIndex(
                name: "IX_JournalLine_AccountId_JournalEntryId",
                table: "JournalLine",
                columns: new[] { "AccountId", "JournalEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalLine_JournalEntryId",
                table: "JournalLine",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_JournalLine_PartyId",
                table: "JournalLine",
                column: "PartyId");

            migrationBuilder.AddForeignKey(
                name: "FK_CashAccount_Account_LinkedAccountId",
                table: "CashAccount",
                column: "LinkedAccountId",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            // Standard Arabic chart of accounts for a plastic recycling / trading factory (codes: 1 assets, 2 liabilities,
            // 3 equity, 4 revenue, 5 cost of sales and production, 6 operating expenses). All seeded accounts are IsSystem.
            var chart = new (string Code, string Name, int Type, string? Parent, bool Posting)[]
            {
                ("1", "الأصول", 1, null, false),
                ("11", "الأصول المتداولة", 1, "1", false),
                ("1101", "النقدية بالخزائن", 1, "11", false),
                ("1102", "النقدية بالبنوك", 1, "11", false),
                ("1103", "العملاء (ذمم مدينة)", 1, "11", true),
                ("1104", "شيكات تحت التحصيل", 1, "11", true),
                ("1105", "المخزون (خامات وفرز ومحبب)", 1, "11", true),
                ("1106", "سلف العاملين", 1, "11", true),
                ("1107", "مصروفات مدفوعة مقدماً", 1, "11", true),
                ("12", "الأصول الثابتة", 1, "1", false),
                ("1201", "الآلات والمعدات (كسارات وخرازات)", 1, "12", true),
                ("1202", "السيارات ووسائل النقل", 1, "12", true),
                ("1203", "الأثاث والتجهيزات", 1, "12", true),
                ("1209", "مجمع إهلاك الأصول الثابتة", 1, "12", true),
                ("2", "الخصوم", 2, null, false),
                ("21", "الخصوم المتداولة", 2, "2", false),
                ("2101", "الموردون (ذمم دائنة)", 2, "21", true),
                ("2102", "أجور مستحقة", 2, "21", true),
                ("2103", "وسيط تكاليف التشغيل المباشرة", 2, "21", true),
                ("2104", "مصروفات مستحقة", 2, "21", true),
                ("2105", "ضرائب مستحقة", 2, "21", true),
                ("22", "الخصوم طويلة الأجل", 2, "2", false),
                ("2201", "قروض بنكية", 2, "22", true),
                ("3", "حقوق الملكية", 3, null, false),
                ("3101", "رأس المال", 3, "3", true),
                ("3102", "أرصدة افتتاحية", 3, "3", true),
                ("3103", "الأرباح المحتجزة", 3, "3", true),
                ("3104", "جاري المالك", 3, "3", true),
                ("4", "الإيرادات", 4, null, false),
                ("41", "إيرادات النشاط", 4, "4", false),
                ("4101", "إيرادات المبيعات", 4, "41", true),
                ("4102", "مردودات المبيعات", 4, "41", true),
                ("4103", "خصم مسموح به", 4, "41", true),
                ("42", "إيرادات أخرى", 4, "4", false),
                ("4201", "إيرادات متنوعة", 4, "42", true),
                ("4202", "أرباح فروق الجرد", 4, "42", true),
                ("5", "تكلفة المبيعات والإنتاج", 5, null, false),
                ("5101", "تكلفة البضاعة المباعة", 5, "5", true),
                ("5102", "مردودات المشتريات", 5, "5", true),
                ("5103", "خصم مكتسب", 5, "5", true),
                ("5201", "مصروفات تصنيع عامة غير موزعة", 5, "5", true),
                ("5202", "خسائر فروق الجرد", 5, "5", true),
                ("6", "المصروفات", 5, null, false),
                ("61", "الأجور", 5, "6", false),
                ("6101", "الأجور والمرتبات", 5, "61", true),
                ("6102", "أجور الوقت الإضافي", 5, "61", true),
                ("62", "مصروفات التشغيل والإدارة", 5, "6", false),
                ("6201", "مصروفات تشغيل عامة", 5, "62", true),
                ("6202", "كهرباء ومياه", 5, "62", true),
                ("6203", "نقل ومشال", 5, "62", true),
                ("6204", "صيانة وقطع غيار", 5, "62", true),
                ("6205", "إيجارات", 5, "62", true),
                ("6206", "مصروفات إدارية ونثرية", 5, "62", true),
                ("6207", "مصروفات بنكية", 5, "62", true),
            };
            foreach (var a in chart)
                migrationBuilder.Sql($@"INSERT INTO [Account] ([Code],[NameAr],[Type],[ParentId],[IsPosting],[IsActive],[IsSystem],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT N'{a.Code}', N'{a.Name}', {a.Type}, {(a.Parent == null ? "NULL" : $"(SELECT [Id] FROM [Account] WHERE [Code] = N'{a.Parent}')")}, {(a.Posting ? 1 : 0)}, 1, 1, SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system';");
            migrationBuilder.Sql(@"
DECLARE @a TABLE ([Code] nvarchar(20), [Id] int);
INSERT INTO @a SELECT [Code], [Id] FROM [Account];
SET IDENTITY_INSERT [AccountingSettings] ON;
INSERT INTO [AccountingSettings] ([Id],[ActivatedOn],[OpeningEntryId],[CashParentAccountId],[BankParentAccountId],[ReceivablesAccountId],[PayablesAccountId],[InventoryAccountId],[CogsAccountId],
 [SalesRevenueAccountId],[SalesReturnsAccountId],[SalesDiscountsAccountId],[PurchaseReturnsAccountId],[PurchaseDiscountsAccountId],[SalariesExpenseAccountId],[OvertimeExpenseAccountId],
 [SalariesPayableAccountId],[EmployeeAdvancesAccountId],[DirectProductionClearingAccountId],[ProductionOverheadAccountId],[PeriodOperatingExpenseAccountId],[InventoryLossAccountId],
 [InventoryGainAccountId],[OpeningEquityAccountId],[RetainedEarningsAccountId],[ChequesInHandAccountId],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT 1, NULL, NULL,
 (SELECT [Id] FROM @a WHERE [Code]=N'1101'), (SELECT [Id] FROM @a WHERE [Code]=N'1102'), (SELECT [Id] FROM @a WHERE [Code]=N'1103'), (SELECT [Id] FROM @a WHERE [Code]=N'2101'),
 (SELECT [Id] FROM @a WHERE [Code]=N'1105'), (SELECT [Id] FROM @a WHERE [Code]=N'5101'), (SELECT [Id] FROM @a WHERE [Code]=N'4101'), (SELECT [Id] FROM @a WHERE [Code]=N'4102'),
 (SELECT [Id] FROM @a WHERE [Code]=N'4103'), (SELECT [Id] FROM @a WHERE [Code]=N'5102'), (SELECT [Id] FROM @a WHERE [Code]=N'5103'), (SELECT [Id] FROM @a WHERE [Code]=N'6101'),
 (SELECT [Id] FROM @a WHERE [Code]=N'6102'), (SELECT [Id] FROM @a WHERE [Code]=N'2102'), (SELECT [Id] FROM @a WHERE [Code]=N'1106'), (SELECT [Id] FROM @a WHERE [Code]=N'2103'),
 (SELECT [Id] FROM @a WHERE [Code]=N'5201'), (SELECT [Id] FROM @a WHERE [Code]=N'6201'), (SELECT [Id] FROM @a WHERE [Code]=N'5202'), (SELECT [Id] FROM @a WHERE [Code]=N'4202'),
 (SELECT [Id] FROM @a WHERE [Code]=N'3102'), (SELECT [Id] FROM @a WHERE [Code]=N'3103'), (SELECT [Id] FROM @a WHERE [Code]=N'1104'),
 SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system';
SET IDENTITY_INSERT [AccountingSettings] OFF;

-- One GL account per existing cash / bank account (code = parent code + 3-digit sequence). Balances are NOT posted:
-- nothing is journaled until an Admin activates accounting and posts the opening entry.
SELECT c.[Id], LEFT(c.[Name], 200) AS [Name], CASE WHEN c.[Type] = 1 THEN N'1101' ELSE N'1102' END
    + RIGHT(N'000' + CAST(ROW_NUMBER() OVER (PARTITION BY c.[Type] ORDER BY c.[Id]) AS nvarchar(10)), 3) AS [Code],
    CASE WHEN c.[Type] = 1 THEN N'1101' ELSE N'1102' END AS [Parent]
INTO #cash FROM [CashAccount] c;
INSERT INTO [Account] ([Code],[NameAr],[Type],[ParentId],[IsPosting],[IsActive],[IsSystem],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
SELECT x.[Code], x.[Name], 1, p.[Id], 1, 1, 1, SYSUTCDATETIME(), N'system', SYSUTCDATETIME(), N'system'
FROM #cash x JOIN [Account] p ON p.[Code] = x.[Parent];
UPDATE c SET [LinkedAccountId] = a.[Id] FROM [CashAccount] c JOIN #cash x ON x.[Id] = c.[Id] JOIN [Account] a ON a.[Code] = x.[Code];
DROP TABLE #cash;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Downgrade is safe only while accounting was never used: no journal entries and settings never activated.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [JournalEntry]) OR EXISTS (SELECT 1 FROM [AccountingSettings] WHERE [ActivatedOn] IS NOT NULL)
    THROW 51061, N'Cannot discard the general ledger (journal entries or an activated cutover exist). Restore a backup instead.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_CashAccount_Account_LinkedAccountId",
                table: "CashAccount");

            migrationBuilder.DropTable(
                name: "AccountingSettings");

            migrationBuilder.DropTable(
                name: "ExpenseCategoryAccount");

            migrationBuilder.DropTable(
                name: "JournalLine");

            migrationBuilder.DropTable(
                name: "Account");

            migrationBuilder.DropTable(
                name: "JournalEntry");

            migrationBuilder.DropIndex(
                name: "IX_CashAccount_LinkedAccountId",
                table: "CashAccount");

            migrationBuilder.DropColumn(
                name: "LinkedAccountId",
                table: "CashAccount");
        }
    }
}
