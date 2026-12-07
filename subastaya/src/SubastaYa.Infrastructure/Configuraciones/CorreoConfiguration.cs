using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class CorreoConfiguration : IEntityTypeConfiguration<Correo>
{
    public void Configure(EntityTypeBuilder<Correo> builder)
    {
        builder.ToTable("correo", t =>
            t.HasCheckConstraint("ck_estado_correo", "estado IN ('pendiente', 'leido', 'cobrado', 'devuelto')"));

        builder.HasKey(c => c.IdCorreo);
        builder.Property(c => c.IdCorreo).HasColumnName("id_correo");
        builder.Property(c => c.IdDestinatario).HasColumnName("id_destinatario");
        builder.Property(c => c.IdItem).HasColumnName("id_item");
        builder.Property(c => c.Cantidad).HasColumnName("cantidad").HasDefaultValue(0);
        builder.Property(c => c.Oro).HasColumnName("oro").HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        builder.Property(c => c.Asunto).HasColumnName("asunto").HasMaxLength(150).IsRequired();
        builder.Property(c => c.Estado).HasColumnName("estado").HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.EstadoCorreo.Pendiente)
            .HasConversion(v => ConversionesDeEnum.EstadoCorreoA(v), v => ConversionesDeEnum.EstadoCorreoDe(v));
        builder.Property(c => c.Fecha).HasColumnName("fecha").IsRequired();

        builder.HasIndex(c => c.IdDestinatario);

        builder.HasOne(c => c.Destinatario)
            .WithMany(p => p.Correos)
            .HasForeignKey(c => c.IdDestinatario)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.Item)
            .WithMany(i => i.Correos)
            .HasForeignKey(c => c.IdItem)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
