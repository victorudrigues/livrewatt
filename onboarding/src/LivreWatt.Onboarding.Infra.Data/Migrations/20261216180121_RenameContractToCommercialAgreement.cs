using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LivreWatt.Onboarding.Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameContractToCommercialAgreement : Migration
    {
        // O EF gerou apagar e recriar a tabela, o que descartaria os acordos já gravados.
        // Como é só mudança de nome, a migration foi ajustada à mão para renomear:
        // a chave primária é apagada e recriada porque o nome dela leva o nome da tabela.
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Contracts",
                table: "Contracts");

            migrationBuilder.RenameTable(
                name: "Contracts",
                newName: "CommercialAgreements");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommercialAgreements",
                table: "CommercialAgreements",
                column: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_Contracts_ConsumerUnitCode_StartDate_EndDate",
                table: "CommercialAgreements",
                newName: "IX_CommercialAgreements_ConsumerUnitCode_StartDate_EndDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_CommercialAgreements",
                table: "CommercialAgreements");

            migrationBuilder.RenameTable(
                name: "CommercialAgreements",
                newName: "Contracts");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Contracts",
                table: "Contracts",
                column: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_CommercialAgreements_ConsumerUnitCode_StartDate_EndDate",
                table: "Contracts",
                newName: "IX_Contracts_ConsumerUnitCode_StartDate_EndDate");
        }
    }
}
