using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Today.Domain.Pedidos;

namespace Today.Infrastructure.Persistence.Configurations;

public class HistorialEstadoPedidoConfiguration : IEntityTypeConfiguration<HistorialEstadoPedido>
{
    public void Configure(EntityTypeBuilder<HistorialEstadoPedido> builder)
    {
        builder.ToTable("HistorialesEstadoPedido");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.PedidoId).IsRequired();

        builder.Property(h => h.EstadoAnterior)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(h => h.EstadoNuevo)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(h => h.Fecha)
            .HasConversion(ConversorFechaUtc.Instancia)
            .IsRequired();

        builder.HasOne<Pedido>()
            .WithMany()
            .HasForeignKey(h => h.PedidoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(h => new { h.PedidoId, h.Fecha });
    }
}
