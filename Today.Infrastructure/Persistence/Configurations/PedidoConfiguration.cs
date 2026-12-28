using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Today.Domain.Pedidos;
using Today.Domain.Tiendas;

namespace Today.Infrastructure.Persistence.Configurations;

public class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("Pedidos");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.TiendaId).IsRequired();

        builder.Property(p => p.ClienteNombre)
            .HasMaxLength(Pedido.LongitudMaximaCliente)
            .IsRequired();

        builder.ComplexProperty(p => p.Telefono, telefono =>
        {
            telefono.Property(x => x.Valor)
                .HasColumnName("Telefono")
                .HasMaxLength(15)
                .IsRequired();
        });

        builder.Property(p => p.Monto)
            .HasPrecision(18, 2)
            .IsRequired();

        // Se guardan los nombres del enum como texto, igual que viajan en la API.
        builder.Property(p => p.Estado)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(p => p.FechaEntrega)
            .IsRequired();

        builder.Property(p => p.Notas)
            .HasMaxLength(Pedido.LongitudMaximaNotas);

        builder.Property(p => p.Origen)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(p => p.CreadoEn)
            .HasConversion(ConversorFechaUtc.Instancia)
            .IsRequired();

        builder.Property(p => p.EliminadoEn)
            .HasConversion(ConversorFechaUtc.Instancia);

        builder.Ignore(p => p.EstaEliminado);

        builder.HasOne<Tienda>()
            .WithMany()
            .HasForeignKey(p => p.TiendaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.TiendaId, p.Estado });
        builder.HasIndex(p => new { p.TiendaId, p.FechaEntrega });
        builder.HasIndex(p => new { p.TiendaId, p.CreadoEn });
        builder.HasIndex(p => new { p.TiendaId, p.ClienteNombre });
        builder.HasIndex(p => new { p.TiendaId, p.Telefono.Valor });
    }
}
