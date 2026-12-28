using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Today.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228192452_InicialUsuarios : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Usuarios",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Usuarios", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "TokensRecuperacion",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Expira = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UsadoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TokensRecuperacion", x => x.Id);
                table.ForeignKey(
                    name: "FK_TokensRecuperacion_Usuarios_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "Usuarios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TokensRecuperacion_TokenHash",
            table: "TokensRecuperacion",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TokensRecuperacion_UsuarioId",
            table: "TokensRecuperacion",
            column: "UsuarioId");

        migrationBuilder.CreateIndex(
            name: "IX_Usuarios_Email",
            table: "Usuarios",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TokensRecuperacion");

        migrationBuilder.DropTable(
            name: "Usuarios");
    }
}
