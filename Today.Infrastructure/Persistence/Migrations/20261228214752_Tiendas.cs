using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Today.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228214752_Tiendas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tiendas",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                Rubro = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                TelefonoWhatsapp = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tiendas", x => x.Id);
                table.ForeignKey(
                    name: "FK_Tiendas_Usuarios_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "Usuarios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Tiendas_UsuarioId",
            table: "Tiendas",
            column: "UsuarioId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Tiendas");
    }
}
