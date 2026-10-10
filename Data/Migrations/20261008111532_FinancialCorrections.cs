using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinancialCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinancialCorrection",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseId = table.Column<int>(type: "int", nullable: true),
                    WorkerAdvanceId = table.Column<int>(type: "int", nullable: true),
                    AssociationPaymentId = table.Column<int>(type: "int", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialCorrection", x => x.Id);
                    table.CheckConstraint("CK_FinancialCorrection", "[Amount]<0 AND LEN(LTRIM(RTRIM([Reason])))>0 AND (CASE WHEN [ExpenseId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [WorkerAdvanceId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [AssociationPaymentId] IS NULL THEN 0 ELSE 1 END)=1");
                    table.ForeignKey(
                        name: "FK_FinancialCorrection_AssociationPayment_AssociationPaymentId",
                        column: x => x.AssociationPaymentId,
                        principalTable: "AssociationPayment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinancialCorrection_Expense_ExpenseId",
                        column: x => x.ExpenseId,
                        principalTable: "Expense",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinancialCorrection_WorkerAdvance_WorkerAdvanceId",
                        column: x => x.WorkerAdvanceId,
                        principalTable: "WorkerAdvance",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinancialCorrection_AssociationPaymentId",
                table: "FinancialCorrection",
                column: "AssociationPaymentId",
                unique: true,
                filter: "[AssociationPaymentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialCorrection_ExpenseId",
                table: "FinancialCorrection",
                column: "ExpenseId",
                unique: true,
                filter: "[ExpenseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialCorrection_WorkerAdvanceId",
                table: "FinancialCorrection",
                column: "WorkerAdvanceId",
                unique: true,
                filter: "[WorkerAdvanceId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinancialCorrection");
        }
    }
}
