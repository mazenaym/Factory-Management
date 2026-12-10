using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class SalesAndPurchaseReturns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CashTransaction_Kind",
                table: "CashTransaction");

            migrationBuilder.CreateTable(
                name: "DocumentReturn",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    OriginalDocumentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<int>(type: "int", nullable: false),
                    ReasonText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RefundAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RefundCashAccountId = table.Column<int>(type: "int", nullable: true),
                    RefundTransactionId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentReturn", x => x.Id);
                    table.CheckConstraint("CK_DocumentReturn_Original", "[OriginalDocumentId]<>[DocumentId]");
                    table.CheckConstraint("CK_DocumentReturn_Reason", "[Reason] BETWEEN 1 AND 7 AND LEN(LTRIM(RTRIM([ReasonText])))>0");
                    table.CheckConstraint("CK_DocumentReturn_Refund", "([RefundAmount]=0 AND [RefundCashAccountId] IS NULL AND [RefundTransactionId] IS NULL) OR ([RefundAmount]>0 AND [RefundCashAccountId] IS NOT NULL AND [RefundTransactionId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_DocumentReturn_CashAccount_RefundCashAccountId",
                        column: x => x.RefundCashAccountId,
                        principalTable: "CashAccount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentReturn_CashTransaction_RefundTransactionId",
                        column: x => x.RefundTransactionId,
                        principalTable: "CashTransaction",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentReturn_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentReturn_Documents_OriginalDocumentId",
                        column: x => x.OriginalDocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DocumentReturnLine",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentLineId = table.Column<int>(type: "int", nullable: false),
                    OriginalLineId = table.Column<int>(type: "int", nullable: false),
                    Condition = table.Column<int>(type: "int", nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentReturnLine", x => x.Id);
                    table.CheckConstraint("CK_DocumentReturnLine_Condition", "[Condition] IN (1,2) AND [Cost]>=0 AND [OriginalLineId]<>[DocumentLineId]");
                    table.ForeignKey(
                        name: "FK_DocumentReturnLine_DocumentLine_DocumentLineId",
                        column: x => x.DocumentLineId,
                        principalTable: "DocumentLine",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentReturnLine_DocumentLine_OriginalLineId",
                        column: x => x.OriginalLineId,
                        principalTable: "DocumentLine",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReturnAllocation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnLineId = table.Column<int>(type: "int", nullable: false),
                    SalesAllocationId = table.Column<int>(type: "int", nullable: true),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnAllocation", x => x.Id);
                    table.CheckConstraint("CK_ReturnAllocation_Quantity", "[Quantity]>0 AND [Cost]>=0");
                    table.ForeignKey(
                        name: "FK_ReturnAllocation_Batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnAllocation_DocumentReturnLine_ReturnLineId",
                        column: x => x.ReturnLineId,
                        principalTable: "DocumentReturnLine",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnAllocation_SaleAllocation_SalesAllocationId",
                        column: x => x.SalesAllocationId,
                        principalTable: "SaleAllocation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry",
                sql: "[SourceType] BETWEEN 1 AND 21");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CashTransaction_Kind",
                table: "CashTransaction",
                sql: "[Kind] BETWEEN 1 AND 12");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReturn_DocumentId",
                table: "DocumentReturn",
                column: "DocumentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReturn_OriginalDocumentId",
                table: "DocumentReturn",
                column: "OriginalDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReturn_RefundCashAccountId",
                table: "DocumentReturn",
                column: "RefundCashAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReturn_RefundTransactionId",
                table: "DocumentReturn",
                column: "RefundTransactionId",
                unique: true,
                filter: "[RefundTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReturnLine_DocumentLineId",
                table: "DocumentReturnLine",
                column: "DocumentLineId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentReturnLine_OriginalLineId",
                table: "DocumentReturnLine",
                column: "OriginalLineId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnAllocation_BatchId",
                table: "ReturnAllocation",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnAllocation_ReturnLineId",
                table: "ReturnAllocation",
                column: "ReturnLineId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnAllocation_SalesAllocationId",
                table: "ReturnAllocation",
                column: "SalesAllocationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse a downgrade that would discard posted returns (documents, credit/debit notes, refunds or journals).
            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [DocumentReturn])
   OR EXISTS (SELECT 1 FROM [Documents] WHERE [Kind] IN (7,8))
   OR EXISTS (SELECT 1 FROM [JournalEntry] WHERE [SourceType] IN (20,21) OR [OriginalSourceType] IN (20,21))
   OR EXISTS (SELECT 1 FROM [CashTransaction] WHERE [Kind] = 12)
THROW 51080, N'لا يمكن التراجع عن TASK-055: توجد مرتجعات مبيعات أو مشتريات مرحّلة ستُفقد.', 1;");

            migrationBuilder.DropTable(
                name: "DocumentReturn");

            migrationBuilder.DropTable(
                name: "ReturnAllocation");

            migrationBuilder.DropTable(
                name: "DocumentReturnLine");

            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CashTransaction_Kind",
                table: "CashTransaction");

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry",
                sql: "[SourceType] BETWEEN 1 AND 19");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CashTransaction_Kind",
                table: "CashTransaction",
                sql: "[Kind] BETWEEN 1 AND 11");
        }
    }
}
