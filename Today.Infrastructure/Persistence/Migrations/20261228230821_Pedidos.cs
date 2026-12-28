using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Today.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228230821_Pedidos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Pedidos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TiendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ClienteNombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Estado = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                FechaEntrega = table.Column<DateOnly>(type: "date", nullable: false),
                Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Origen = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                CreadoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                EliminadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                Telefono = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Pedidos", x => x.Id);
                table.ForeignKey(
                    name: "FK_Pedidos_Tiendas_TiendaId",
                    column: x => x.TiendaId,
                    principalTable: "Tiendas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "HistorialesEstadoPedido",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EstadoAnterior = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                EstadoNuevo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HistorialesEstadoPedido", x => x.Id);
                table.ForeignKey(
                    name: "FK_HistorialesEstadoPedido_Pedidos_PedidoId",
                    column: x => x.PedidoId,
                    principalTable: "Pedidos",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_HistorialesEstadoPedido_PedidoId_Fecha",
            table: "HistorialesEstadoPedido",
            columns: new[] { "PedidoId", "Fecha" });

        migrationBuilder.CreateIndex(
            name: "IX_Pedidos_TiendaId_ClienteNombre",
            table: "Pedidos",
            columns: new[] { "TiendaId", "ClienteNombre" });

        migrationBuilder.CreateIndex(
            name: "IX_Pedidos_TiendaId_CreadoEn",
            table: "Pedidos",
            columns: new[] { "TiendaId", "CreadoEn" });

        migrationBuilder.CreateIndex(
            name: "IX_Pedidos_TiendaId_Estado",
            table: "Pedidos",
            columns: new[] { "TiendaId", "Estado" });

        migrationBuilder.CreateIndex(
            name: "IX_Pedidos_TiendaId_FechaEntrega",
            table: "Pedidos",
            columns: new[] { "TiendaId", "FechaEntrega" });

        migrationBuilder.CreateIndex(
            name: "IX_Pedidos_TiendaId_Telefono",
            table: "Pedidos",
            columns: new[] { "TiendaId", "Telefono" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "HistorialesEstadoPedido");

        migrationBuilder.DropTable(
            name: "Pedidos");
    }
}
