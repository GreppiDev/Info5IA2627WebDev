using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BibliotecaAPI.Migrations;

/// <inheritdoc />
public partial class _20261202172624_PrimaMigrazione : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Utenti",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                Nome = table.Column<string>(type: "nvarchar(60)", nullable: false),
                Cognome = table.Column<string>(type: "nvarchar(60)", nullable: false),
                Email = table.Column<string>(type: "nvarchar(120)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Utenti", x => x.Id);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Prestiti",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                UtenteId = table.Column<int>(type: "int", nullable: false),
                DataPrestito = table.Column<DateOnly>(type: "date", nullable: false),
                DataScadenza = table.Column<DateOnly>(type: "date", nullable: false),
                Restituito = table.Column<bool>(type: "tinyint(1)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Prestiti", x => x.Id);
                table.ForeignKey(
                    name: "FK_Prestiti_Utenti_UtenteId",
                    column: x => x.UtenteId,
                    principalTable: "Utenti",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_Prestiti_UtenteId",
            table: "Prestiti",
            column: "UtenteId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Prestiti");

        migrationBuilder.DropTable(
            name: "Utenti");
    }
}
