using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpenseClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AccountingTreatment",
                table: "Expense",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AllocationStatus",
                table: "Expense",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InventoryBatchId",
                table: "Expense",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ExpenseClassificationReview",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseId = table.Column<int>(type: "int", nullable: false),
                    AccountingTreatment = table.Column<int>(type: "int", nullable: false),
                    AllocationStatus = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    InventoryBatchId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseClassificationReview", x => x.Id);
                    table.CheckConstraint("CK_ExpenseReview_Treatment", "LEN(LTRIM(RTRIM([Reason])))>0 AND (([AccountingTreatment]=1 AND [AllocationStatus]=2 AND [DocumentId] IS NOT NULL) OR ([AccountingTreatment]=2 AND [AllocationStatus]=1 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL) OR ([AccountingTreatment]=3 AND [AllocationStatus]=0 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL))");
                    table.ForeignKey(
                        name: "FK_ExpenseClassificationReview_Batches_InventoryBatchId",
                        column: x => x.InventoryBatchId,
                        principalTable: "Batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpenseClassificationReview_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpenseClassificationReview_Expense_ExpenseId",
                        column: x => x.ExpenseId,
                        principalTable: "Expense",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExpenseDirectCostLink",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    CostKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseDirectCostLink", x => x.Id);
                    table.CheckConstraint("CK_ExpenseCostLink_Key", "LEN(LTRIM(RTRIM([CostKey])))>0");
                    table.ForeignKey(
                        name: "FK_ExpenseDirectCostLink_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpenseDirectCostLink_Expense_ExpenseId",
                        column: x => x.ExpenseId,
                        principalTable: "Expense",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Expense_InventoryBatchId",
                table: "Expense",
                column: "InventoryBatchId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Expense_Treatment",
                table: "Expense",
                sql: "([AccountingTreatment] IS NULL AND [AllocationStatus] IS NULL AND [InventoryBatchId] IS NULL) OR ([AccountingTreatment] IS NOT NULL AND [AllocationStatus] IS NOT NULL AND (([AccountingTreatment]=1 AND [AllocationStatus]=2 AND [DocumentId] IS NOT NULL) OR ([AccountingTreatment]=2 AND [AllocationStatus]=1 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL) OR ([AccountingTreatment]=3 AND [AllocationStatus]=0 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL)))");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseClassificationReview_DocumentId",
                table: "ExpenseClassificationReview",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseClassificationReview_ExpenseId",
                table: "ExpenseClassificationReview",
                column: "ExpenseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseClassificationReview_InventoryBatchId",
                table: "ExpenseClassificationReview",
                column: "InventoryBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseDirectCostLink_CostKey",
                table: "ExpenseDirectCostLink",
                column: "CostKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseDirectCostLink_DocumentId",
                table: "ExpenseDirectCostLink",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseDirectCostLink_ExpenseId",
                table: "ExpenseDirectCostLink",
                column: "ExpenseId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Expense_Batches_InventoryBatchId",
                table: "Expense",
                column: "InventoryBatchId",
                principalTable: "Batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [ExpenseClassificationReview])
                   OR EXISTS (SELECT 1 FROM [ExpenseDirectCostLink])
                   OR EXISTS (SELECT 1 FROM [Expense] WHERE [AccountingTreatment] IS NOT NULL)
                    THROW 51045, N'Cannot downgrade classified expense history without losing accounting audit evidence. Preserve evidence and prepare a reviewed rollback plan.', 1;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_Expense_Batches_InventoryBatchId",
                table: "Expense");

            migrationBuilder.DropTable(
                name: "ExpenseClassificationReview");

            migrationBuilder.DropTable(
                name: "ExpenseDirectCostLink");

            migrationBuilder.DropIndex(
                name: "IX_Expense_InventoryBatchId",
                table: "Expense");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Expense_Treatment",
                table: "Expense");

            migrationBuilder.DropColumn(
                name: "AccountingTreatment",
                table: "Expense");

            migrationBuilder.DropColumn(
                name: "AllocationStatus",
                table: "Expense");

            migrationBuilder.DropColumn(
                name: "InventoryBatchId",
                table: "Expense");
        }
    }
}
