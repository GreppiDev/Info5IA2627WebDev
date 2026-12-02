using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BibliotecaAPI.Migrations;

/// <inheritdoc />
public partial class _20261202172709_SecondaMigrazione : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Libri",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                Titolo = table.Column<string>(type: "nvarchar(150)", nullable: false),
                Autore = table.Column<string>(type: "nvarchar(100)", nullable: false),
                CopieDisponibili = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Libri", x => x.Id);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "PrestitiLibri",
            columns: table => new
            {
                PrestitoId = table.Column<int>(type: "int", nullable: false),
                LibroId = table.Column<int>(type: "int", nullable: false),
                Quantita = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PrestitiLibri", x => new { x.PrestitoId, x.LibroId });
                table.ForeignKey(
                    name: "FK_PrestitiLibri_Libri_LibroId",
                    column: x => x.LibroId,
                    principalTable: "Libri",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PrestitiLibri_Prestiti_PrestitoId",
                    column: x => x.PrestitoId,
                    principalTable: "Prestiti",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "IX_PrestitiLibri_LibroId",
            table: "PrestitiLibri",
            column: "LibroId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PrestitiLibri");

        migrationBuilder.DropTable(
            name: "Libri");
    }
}
