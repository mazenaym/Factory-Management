using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class PurchaseAdditionalExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PurchaseDocumentId",
                table: "Expense",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Expense_PurchaseDocumentId",
                table: "Expense",
                column: "PurchaseDocumentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Expense_Documents_PurchaseDocumentId",
                table: "Expense",
                column: "PurchaseDocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [Expense] WHERE [PurchaseDocumentId] IS NOT NULL) THROW 51050, N'Cannot discard saved purchase expense links.', 1;");
            migrationBuilder.DropForeignKey(
                name: "FK_Expense_Documents_PurchaseDocumentId",
                table: "Expense");

            migrationBuilder.DropIndex(
                name: "IX_Expense_PurchaseDocumentId",
                table: "Expense");

            migrationBuilder.DropColumn(
                name: "PurchaseDocumentId",
                table: "Expense");
        }
    }
}
