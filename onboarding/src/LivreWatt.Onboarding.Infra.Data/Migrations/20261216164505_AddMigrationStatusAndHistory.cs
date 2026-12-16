using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LivreWatt.Onboarding.Infra.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMigrationStatusAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MigrationRequests_ConsumerUnitCode",
                table: "MigrationRequests");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "MigrationRequests",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "MigrationRequests",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "MigrationStatusHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MigrationRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MigrationStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MigrationStatusHistory_MigrationRequests_MigrationRequestId",
                        column: x => x.MigrationRequestId,
                        principalTable: "MigrationRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MigrationRequests_ConsumerUnitCode",
                table: "MigrationRequests",
                column: "ConsumerUnitCode",
                unique: true,
                filter: "[Status] <> 5 AND [Status] <> 6");

            migrationBuilder.CreateIndex(
                name: "IX_MigrationStatusHistory_MigrationRequestId",
                table: "MigrationStatusHistory",
                column: "MigrationRequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MigrationStatusHistory");

            migrationBuilder.DropIndex(
                name: "IX_MigrationRequests_ConsumerUnitCode",
                table: "MigrationRequests");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "MigrationRequests");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "MigrationRequests");

            migrationBuilder.CreateIndex(
                name: "IX_MigrationRequests_ConsumerUnitCode",
                table: "MigrationRequests",
                column: "ConsumerUnitCode",
                unique: true);
        }
    }
}
