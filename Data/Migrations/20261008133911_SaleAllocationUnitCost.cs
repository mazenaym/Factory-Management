using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class SaleAllocationUnitCost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [SaleAllocation] WHERE [Quantity] <= 0 OR [Cost] < 0)
                    THROW 51047, N'Cannot backfill sale unit cost: invalid historical allocation quantity or cost. Review the source records.', 1;
                IF EXISTS (
                    SELECT 1 FROM [DocumentLine] AS l INNER JOIN [Documents] AS d ON d.[Id] = l.[DocumentId]
                    WHERE d.[Kind] = 1 AND l.[Quantity] <> COALESCE(
                        (SELECT SUM(a.[Quantity]) FROM [SaleAllocation] AS a WHERE a.[DocumentLineId] = l.[Id]), 0))
                    THROW 51047, N'Cannot backfill sale unit cost: historical sale allocations do not reconcile to line quantity. Review the source records.', 1;
                """);
            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "SaleAllocation",
                type: "decimal(21,6)",
                precision: 21,
                scale: 6,
                nullable: true);

            // Saved cost and quantity are historical evidence. Current batch balances,
            // prices and rates must never participate in this backfill.
            migrationBuilder.Sql("""
                UPDATE [SaleAllocation]
                SET [UnitCost] = ROUND(CONVERT(decimal(28,12), [Cost]) / [Quantity], 6, 1);
                """);

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost", table: "SaleAllocation", type: "decimal(21,6)",
                precision: 21, scale: 6, nullable: false,
                oldClrType: typeof(decimal), oldType: "decimal(21,6)",
                oldPrecision: 21, oldScale: 6, oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "SaleAllocation");
        }
    }
}
