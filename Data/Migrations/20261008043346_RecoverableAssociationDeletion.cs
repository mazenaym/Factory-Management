using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlasticFactoryManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecoverableAssociationDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "SavingAssociation",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "AssociationInstallment",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "SavingAssociation");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "AssociationInstallment");
        }
    }
}
