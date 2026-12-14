using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LivreWatt.Onboarding.Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MigrationRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConsumerUnitCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    MigrationDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MigrationRequests", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MigrationRequests_ConsumerUnitCode",
                table: "MigrationRequests",
                column: "ConsumerUnitCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MigrationRequests");
        }
    }
}
