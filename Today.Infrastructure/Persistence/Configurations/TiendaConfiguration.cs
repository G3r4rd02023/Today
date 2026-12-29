using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Today.Domain.Tiendas;
using Today.Domain.Usuarios;

namespace Today.Infrastructure.Persistence.Configurations;

public class TiendaConfiguration : IEntityTypeConfiguration<Tienda>
{
    public void Configure(EntityTypeBuilder<Tienda> builder)
    {
        builder.ToTable("Tiendas");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Nombre)
            .HasMaxLength(Tienda.LongitudMaximaNombre)
            .IsRequired();

        // Se guarda el código ISO (MXN, COP...) como texto, igual que viaja en la API.
        builder.Property(t => t.Moneda)
            .HasConversion<string>()
            .HasMaxLength(3)
            .IsRequired();

        builder.ComplexProperty(t => t.TelefonoWhatsapp, telefono =>
        {
            telefono.Property(x => x.Valor)
                .HasColumnName("TelefonoWhatsapp")
                .HasMaxLength(15)
                .IsRequired();
        });

        builder.Property(t => t.Rubro)
            .HasMaxLength(Tienda.LongitudMaximaRubro);

        builder.Property(t => t.ZonaHorariaId)
            .HasMaxLength(100)
            .IsRequired()
            .HasDefaultValue(Tienda.ZonaHorariaPorDefecto);

        // Un usuario tiene como máximo una tienda en el MVP.
        builder.HasOne<Usuario>()
            .WithOne()
            .HasForeignKey<Tienda>(t => t.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.UsuarioId).IsUnique();
    }
}
