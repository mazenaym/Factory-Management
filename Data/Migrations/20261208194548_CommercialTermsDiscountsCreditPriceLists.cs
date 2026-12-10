using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class CommercialTermsDiscountsCreditPriceLists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommercialSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaxLineDiscountPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MaxDocumentDiscountPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommercialSettings", x => x.Id);
                    table.CheckConstraint("CK_CommercialSettings_Percent", "[MaxLineDiscountPercent] BETWEEN 0 AND 100 AND [MaxDocumentDiscountPercent] BETWEEN 0 AND 100");
                });

            migrationBuilder.CreateTable(
                name: "PaymentTerm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DaysNet = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTerm", x => x.Id);
                    table.CheckConstraint("CK_PaymentTerm_Days", "[DaysNet] BETWEEN 0 AND 3650 AND LEN(LTRIM(RTRIM([Name])))>0");
                });

            migrationBuilder.CreateTable(
                name: "PriceList",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceList", x => x.Id);
                    table.CheckConstraint("CK_PriceList_Kind", "[Kind] IN (1,2) AND LEN(LTRIM(RTRIM([Name])))>0");
                    table.CheckConstraint("CK_PriceList_Validity", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom]<=[ValidTo]");
                });

            migrationBuilder.CreateTable(
                name: "DocumentCommercialTerms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    PaymentTermId = table.Column<int>(type: "int", nullable: true),
                    DaysNet = table.Column<int>(type: "int", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    GrossTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineDiscountTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DocumentDiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreditOverrideReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreditOverrideBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentCommercialTerms", x => x.Id);
                    table.CheckConstraint("CK_DocumentCommercialTerms_Days", "[DaysNet] BETWEEN 0 AND 3650");
                    table.CheckConstraint("CK_DocumentCommercialTerms_Discount", "[GrossTotal]>=0 AND [LineDiscountTotal]>=0 AND [DocumentDiscountAmount]>=0 AND [DiscountTotal]=[LineDiscountTotal]+[DocumentDiscountAmount] AND [DiscountTotal]<=[GrossTotal]");
                    table.CheckConstraint("CK_DocumentCommercialTerms_Override", "LEN([CreditOverrideReason])=0 OR LEN(LTRIM(RTRIM([CreditOverrideBy])))>0");
                    table.ForeignKey(
                        name: "FK_DocumentCommercialTerms_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentCommercialTerms_PaymentTerm_PaymentTermId",
                        column: x => x.PaymentTermId,
                        principalTable: "PaymentTerm",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PartyCommercialTerms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PartyId = table.Column<int>(type: "int", nullable: false),
                    DefaultPaymentTermId = table.Column<int>(type: "int", nullable: true),
                    PriceListId = table.Column<int>(type: "int", nullable: true),
                    CreditLimit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MaxOverdueDays = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartyCommercialTerms", x => x.Id);
                    table.CheckConstraint("CK_PartyCommercialTerms_Limits", "([CreditLimit] IS NULL OR [CreditLimit]>=0) AND ([MaxOverdueDays] IS NULL OR [MaxOverdueDays] BETWEEN 0 AND 3650)");
                    table.ForeignKey(
                        name: "FK_PartyCommercialTerms_Parties_PartyId",
                        column: x => x.PartyId,
                        principalTable: "Parties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartyCommercialTerms_PaymentTerm_DefaultPaymentTermId",
                        column: x => x.DefaultPaymentTermId,
                        principalTable: "PaymentTerm",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartyCommercialTerms_PriceList_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "PriceList",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PriceListItem",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PriceListId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    PricePerKg = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    MinQuantityKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceListItem", x => x.Id);
                    table.CheckConstraint("CK_PriceListItem_Values", "[PricePerKg]>=0 AND [PricePerKg]<=999999 AND [MinQuantityKg]>=0");
                    table.ForeignKey(
                        name: "FK_PriceListItem_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PriceListItem_PriceList_PriceListId",
                        column: x => x.PriceListId,
                        principalTable: "PriceList",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DocumentLineCommercial",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentLineId = table.Column<int>(type: "int", nullable: false),
                    GrossTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DocumentDiscountShare = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PriceSource = table.Column<int>(type: "int", nullable: false),
                    PriceListItemId = table.Column<int>(type: "int", nullable: true),
                    ListUnitPrice = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentLineCommercial", x => x.Id);
                    table.CheckConstraint("CK_DocumentLineCommercial_Discount", "[GrossTotal]>=0 AND [DiscountAmount]>=0 AND [DocumentDiscountShare]>=0 AND [DiscountAmount]+[DocumentDiscountShare]<=[GrossTotal] AND ([DiscountPercent] IS NULL OR [DiscountPercent] BETWEEN 0 AND 100)");
                    table.CheckConstraint("CK_DocumentLineCommercial_Source", "([PriceSource]=1 AND [PriceListItemId] IS NULL) OR ([PriceSource]=2 AND [PriceListItemId] IS NOT NULL AND [ListUnitPrice] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_DocumentLineCommercial_DocumentLine_DocumentLineId",
                        column: x => x.DocumentLineId,
                        principalTable: "DocumentLine",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentLineCommercial_PriceListItem_PriceListItemId",
                        column: x => x.PriceListItemId,
                        principalTable: "PriceListItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentCommercialTerms_DocumentId",
                table: "DocumentCommercialTerms",
                column: "DocumentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentCommercialTerms_DueDate",
                table: "DocumentCommercialTerms",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentCommercialTerms_PaymentTermId",
                table: "DocumentCommercialTerms",
                column: "PaymentTermId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentLineCommercial_DocumentLineId",
                table: "DocumentLineCommercial",
                column: "DocumentLineId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentLineCommercial_PriceListItemId",
                table: "DocumentLineCommercial",
                column: "PriceListItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyCommercialTerms_DefaultPaymentTermId",
                table: "PartyCommercialTerms",
                column: "DefaultPaymentTermId");

            migrationBuilder.CreateIndex(
                name: "IX_PartyCommercialTerms_PartyId",
                table: "PartyCommercialTerms",
                column: "PartyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartyCommercialTerms_PriceListId",
                table: "PartyCommercialTerms",
                column: "PriceListId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTerm_Name",
                table: "PaymentTerm",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceList_DefaultPerKind",
                table: "PriceList",
                column: "Kind",
                unique: true,
                filter: "[IsDefault]=1");

            migrationBuilder.CreateIndex(
                name: "IX_PriceList_Name",
                table: "PriceList",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceListItem_ItemId",
                table: "PriceListItem",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceListItem_PriceListId_ItemId_MinQuantityKg",
                table: "PriceListItem",
                columns: new[] { "PriceListId", "ItemId", "MinQuantityKg" },
                unique: true,
                filter: "[IsActive]=1");
            // TASK-054 seeds. Existing documents get no commercial rows: they read as zero discount, cash term,
            // due date = document date, so every stored Total, ledger entry and journal entry stays unchanged.
            migrationBuilder.Sql(@"INSERT INTO [PaymentTerm] ([Name],[DaysNet],[IsActive],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy]) VALUES
 (N'نقدي',0,1,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration'),
 (N'7 أيام',7,1,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration'),
 (N'15 يوم',15,1,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration'),
 (N'30 يوم',30,1,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration'),
 (N'60 يوم',60,1,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration');
INSERT INTO [CommercialSettings] ([MaxLineDiscountPercent],[MaxDocumentDiscountPercent],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy])
 VALUES (100,100,SYSUTCDATETIME(),N'migration',SYSUTCDATETIME(),N'migration');");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse a downgrade that would discard commercial evidence (gross/discount/due date/override of posted
            // documents, party terms or price lists). Seeded terms and settings alone may be dropped.
            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [DocumentCommercialTerms]) OR EXISTS (SELECT 1 FROM [DocumentLineCommercial])
 OR EXISTS (SELECT 1 FROM [PartyCommercialTerms]) OR EXISTS (SELECT 1 FROM [PriceList])
 THROW 51070, N'لا يمكن التراجع عن TASK-054: توجد مستندات بخصومات/شروط سداد أو قوائم أسعار أو شروط أطراف ستُفقد.', 1;");

            migrationBuilder.DropTable(
                name: "CommercialSettings");

            migrationBuilder.DropTable(
                name: "DocumentCommercialTerms");

            migrationBuilder.DropTable(
                name: "DocumentLineCommercial");

            migrationBuilder.DropTable(
                name: "PartyCommercialTerms");

            migrationBuilder.DropTable(
                name: "PriceListItem");

            migrationBuilder.DropTable(
                name: "PaymentTerm");

            migrationBuilder.DropTable(
                name: "PriceList");
        }
    }
}
