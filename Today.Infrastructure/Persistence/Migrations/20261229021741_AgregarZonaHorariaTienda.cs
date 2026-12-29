using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Today.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229021741_AgregarZonaHorariaTienda : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ZonaHorariaId",
            table: "Tiendas",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "America/Mexico_City");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ZonaHorariaId",
            table: "Tiendas");
    }
}
