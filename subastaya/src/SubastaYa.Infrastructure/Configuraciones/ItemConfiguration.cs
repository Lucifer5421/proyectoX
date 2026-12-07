using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("item");
        builder.HasKey(i => i.IdItem);
        builder.Property(i => i.IdItem).HasColumnName("id_item");
        builder.Property(i => i.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
        builder.Property(i => i.Rareza).HasColumnName("rareza").HasMaxLength(30)
            .HasDefaultValue(Domain.Enums.Rareza.Comun)
            .HasConversion(v => ConversionesDeEnum.RarezaA(v), v => ConversionesDeEnum.RarezaDe(v));
        builder.Property(i => i.NivelRequerido).HasColumnName("nivel_requerido").HasDefaultValue(1);
        builder.Property(i => i.PrecioBase).HasColumnName("precio_base").HasColumnType("numeric(10,2)").HasDefaultValue(0m);
        builder.Property(i => i.WowEntry).HasColumnName("wow_entry");

        builder.HasIndex(i => i.WowEntry).IsUnique();
    }
}
