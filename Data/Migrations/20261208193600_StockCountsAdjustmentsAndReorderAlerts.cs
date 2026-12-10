using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class StockCountsAdjustmentsAndReorderAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry");

            migrationBuilder.CreateTable(
                name: "InventoryAdjustment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    Kg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Reason = table.Column<int>(type: "int", nullable: false),
                    ReasonText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    CancellationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryAdjustment", x => x.Id);
                    table.CheckConstraint("CK_InventoryAdjustment_Kg", "[Kg]<>0");
                    table.CheckConstraint("CK_InventoryAdjustment_Reason", "[Reason] BETWEEN 1 AND 7 AND LEN(LTRIM(RTRIM([ReasonText])))>0");
                    table.CheckConstraint("CK_InventoryAdjustment_Status", "[Status]<>1 OR LEN(LTRIM(RTRIM([CancellationReason])))>0");
                    table.ForeignKey(
                        name: "FK_InventoryAdjustment_Batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryAdjustment_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemStockLevel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    MinStockKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    ReorderKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemStockLevel", x => x.Id);
                    table.CheckConstraint("CK_ItemStockLevel_Thresholds", "([MinStockKg] IS NULL OR [MinStockKg]>=0) AND ([ReorderKg] IS NULL OR [ReorderKg]>=0) AND ([MinStockKg] IS NULL OR [ReorderKg] IS NULL OR [MinStockKg]<=[ReorderKg]) AND ([ReorderKg] IS NULL OR [MinStockKg] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ItemStockLevel_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockCount",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: true),
                    Stage = table.Column<int>(type: "int", nullable: true),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockCount", x => x.Id);
                    table.CheckConstraint("CK_StockCount_Cancellation", "[Status]<>3 OR LEN(LTRIM(RTRIM([CancellationReason])))>0");
                    table.CheckConstraint("CK_StockCount_Document", "([Status]=1 AND [DocumentId] IS NULL) OR ([Status] IN (2,3) AND [DocumentId] IS NOT NULL)");
                    table.CheckConstraint("CK_StockCount_Status", "[Status] IN (1,2,3)");
                    table.ForeignKey(
                        name: "FK_StockCount_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockCount_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockCountLine",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StockCountId = table.Column<int>(type: "int", nullable: false),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    SystemKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    SnapshotUnitCost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    SnapshotMovementId = table.Column<int>(type: "int", nullable: false),
                    CountedKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    DifferenceKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true, computedColumnSql: "[CountedKg]-[SystemKg]", stored: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PostedCost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockCountLine", x => x.Id);
                    table.CheckConstraint("CK_StockCountLine_Counted", "[CountedKg] IS NULL OR [CountedKg]>=0");
                    table.CheckConstraint("CK_StockCountLine_System", "[SystemKg]>=0 AND [SnapshotUnitCost]>=0");
                    table.ForeignKey(
                        name: "FK_StockCountLine_Batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "Batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockCountLine_StockCount_StockCountId",
                        column: x => x.StockCountId,
                        principalTable: "StockCount",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry",
                sql: "[SourceType] BETWEEN 1 AND 19");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryAdjustment_BatchId",
                table: "InventoryAdjustment",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryAdjustment_Date_Reason",
                table: "InventoryAdjustment",
                columns: new[] { "Date", "Reason" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryAdjustment_DocumentId",
                table: "InventoryAdjustment",
                column: "DocumentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryAdjustment_Number",
                table: "InventoryAdjustment",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryAdjustment_RequestKey",
                table: "InventoryAdjustment",
                column: "RequestKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItemStockLevel_ItemId",
                table: "ItemStockLevel",
                column: "ItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockCount_DocumentId",
                table: "StockCount",
                column: "DocumentId",
                unique: true,
                filter: "[DocumentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockCount_ItemId",
                table: "StockCount",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_StockCount_Number",
                table: "StockCount",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockCount_RequestKey",
                table: "StockCount",
                column: "RequestKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockCount_Status_Date",
                table: "StockCount",
                columns: new[] { "Status", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_StockCountLine_BatchId",
                table: "StockCountLine",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_StockCountLine_StockCountId_BatchId",
                table: "StockCountLine",
                columns: new[] { "StockCountId", "BatchId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse to downgrade once TASK-053 data exists: dropping it would orphan stock movements and journal entries
            // (or silently discard configured reorder thresholds). Nothing is cancelled automatically; the operator decides.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [StockCount]) OR EXISTS (SELECT 1 FROM [InventoryAdjustment]) OR EXISTS (SELECT 1 FROM [ItemStockLevel])
   OR EXISTS (SELECT 1 FROM [Documents] WHERE [Kind] IN (5,6))
   OR EXISTS (SELECT 1 FROM [JournalEntry] WHERE [SourceType] = 19 OR [OriginalSourceType] = 19)
    THROW 51053, N'لا يمكن التراجع عن TASK-053: توجد عمليات جرد أو تسويات مخزون أو حدود طلب مسجلة وسيؤدي التراجع إلى فقدها.', 1;");

            migrationBuilder.DropTable(
                name: "InventoryAdjustment");

            migrationBuilder.DropTable(
                name: "ItemStockLevel");

            migrationBuilder.DropTable(
                name: "StockCountLine");

            migrationBuilder.DropTable(
                name: "StockCount");

            migrationBuilder.DropCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry");

            migrationBuilder.AddCheckConstraint(
                name: "CK_JournalEntry_SourceType",
                table: "JournalEntry",
                sql: "[SourceType] BETWEEN 1 AND 18");
        }
    }
}
