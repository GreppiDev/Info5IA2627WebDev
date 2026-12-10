using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FilmAPI.Migrations;

/// <inheritdoc />
public partial class _20261210171808_InitialMigrate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Cinemas",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                Nome = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                Indirizzo = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                Città = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cinemas", x => x.Id);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Registi",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                Nome = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                Cognome = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                Nazionalità = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Registi", x => x.Id);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Films",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                Titolo = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                DataProduzione = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                RegistaId = table.Column<int>(type: "int", nullable: false),
                Durata = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Films", x => x.Id);
                table.ForeignKey(
                    name: "FK_Films_Registi_RegistaId",
                    column: x => x.RegistaId,
                    principalTable: "Registi",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "Proiezioni",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                CinemaId = table.Column<int>(type: "int", nullable: false),
                FilmId = table.Column<int>(type: "int", nullable: false),
                Data = table.Column<DateOnly>(type: "date", nullable: false),
                Ora = table.Column<TimeOnly>(type: "time(6)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Proiezioni", x => x.Id);
                table.ForeignKey(
                    name: "FK_Proiezioni_Cinemas_CinemaId",
                    column: x => x.CinemaId,
                    principalTable: "Cinemas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Proiezioni_Films_FilmId",
                    column: x => x.FilmId,
                    principalTable: "Films",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_Films_RegistaId",
            table: "Films",
            column: "RegistaId");

        migrationBuilder.CreateIndex(
            name: "IX_Proiezioni_CinemaId",
            table: "Proiezioni",
            column: "CinemaId");

        migrationBuilder.CreateIndex(
            name: "IX_Proiezioni_FilmId",
            table: "Proiezioni",
            column: "FilmId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Proiezioni");

        migrationBuilder.DropTable(
            name: "Cinemas");

        migrationBuilder.DropTable(
            name: "Films");

        migrationBuilder.DropTable(
            name: "Registi");
    }
}
