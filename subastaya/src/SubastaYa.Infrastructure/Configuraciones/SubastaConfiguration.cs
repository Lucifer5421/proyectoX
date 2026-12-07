using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class SubastaConfiguration : IEntityTypeConfiguration<Subasta>
{
    public void Configure(EntityTypeBuilder<Subasta> builder)
    {
        builder.ToTable("subasta", t =>
        {
            t.HasCheckConstraint("ck_duracion_subasta", "duracion_horas IN (2, 8, 24)");
            t.HasCheckConstraint("ck_estado_subasta", "estado IN ('activa', 'vendida', 'expirada', 'cancelada')");
        });

        builder.HasKey(s => s.IdSubasta);
        builder.Property(s => s.IdSubasta).HasColumnName("id_subasta");
        builder.Property(s => s.IdVendedor).HasColumnName("id_vendedor");
        builder.Property(s => s.IdItem).HasColumnName("id_item");
        builder.Property(s => s.Cantidad).HasColumnName("cantidad").HasDefaultValue(1);
        builder.Property(s => s.PrecioSalida).HasColumnName("precio_salida").HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(s => s.PrecioCompraDirecta).HasColumnName("precio_compra_directa").HasColumnType("numeric(10,2)");
        builder.Property(s => s.DuracionHoras).HasColumnName("duracion_horas").HasDefaultValue(24);
        builder.Property(s => s.Estado).HasColumnName("estado").HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.EstadoSubasta.Activa)
            .HasConversion(v => ConversionesDeEnum.EstadoSubastaA(v), v => ConversionesDeEnum.EstadoSubastaDe(v));
        builder.Property(s => s.FechaInicio).HasColumnName("fecha_inicio").IsRequired();
        builder.Property(s => s.FechaFin).HasColumnName("fecha_fin").IsRequired();

        builder.HasIndex(s => s.Estado);
        builder.HasIndex(s => s.FechaFin);

        builder.HasOne(s => s.Vendedor)
            .WithMany(p => p.Subastas)
            .HasForeignKey(s => s.IdVendedor)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Item)
            .WithMany(i => i.Subastas)
            .HasForeignKey(s => s.IdItem)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Deposito)
            .WithOne(d => d.Subasta)
            .HasForeignKey<Deposito>(d => d.IdSubasta)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Comision)
            .WithOne(c => c.Subasta)
            .HasForeignKey<Comision>(c => c.IdSubasta)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Transaccion)
            .WithOne(t => t.Subasta)
            .HasForeignKey<Transaccion>(t => t.IdSubasta)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
