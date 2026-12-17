using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LivreWatt.Onboarding.Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChangedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Linhas gravadas antes desta versão não têm autor conhecido: recebem "sistema",
            // o mesmo Actor.Legacy do domínio, em vez de texto vazio que pareceria um autor válido.
            migrationBuilder.AddColumn<string>(
                name: "ChangedById",
                table: "MigrationStatusHistory",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "sistema");

            migrationBuilder.AddColumn<string>(
                name: "ChangedByName",
                table: "MigrationStatusHistory",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "sistema");

            migrationBuilder.AddColumn<string>(
                name: "CreatedById",
                table: "CommercialAgreements",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "sistema");

            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "CommercialAgreements",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "sistema");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChangedById",
                table: "MigrationStatusHistory");

            migrationBuilder.DropColumn(
                name: "ChangedByName",
                table: "MigrationStatusHistory");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "CommercialAgreements");

            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "CommercialAgreements");
        }
    }
}
