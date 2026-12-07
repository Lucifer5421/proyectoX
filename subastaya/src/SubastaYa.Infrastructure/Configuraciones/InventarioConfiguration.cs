using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class InventarioConfiguration : IEntityTypeConfiguration<Inventario>
{
    public void Configure(EntityTypeBuilder<Inventario> builder)
    {
        builder.ToTable("inventario", t =>
            t.HasCheckConstraint("ck_inventario_cantidad", "cantidad > 0"));

        builder.HasKey(i => i.IdInventario);
        builder.Property(i => i.IdInventario).HasColumnName("id_inventario");
        builder.Property(i => i.IdPersonaje).HasColumnName("id_personaje");
        builder.Property(i => i.IdItem).HasColumnName("id_item");
        builder.Property(i => i.Cantidad).HasColumnName("cantidad").HasDefaultValue(1);

        builder.HasIndex(i => i.IdPersonaje);
        builder.HasIndex(i => new { i.IdPersonaje, i.IdItem }).IsUnique();

        builder.HasOne(i => i.Personaje)
            .WithMany(p => p.Inventario)
            .HasForeignKey(i => i.IdPersonaje)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Item)
            .WithMany(i => i.Inventarios)
            .HasForeignKey(i => i.IdItem)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
