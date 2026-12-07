using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class PujaConfiguration : IEntityTypeConfiguration<Puja>
{
    public void Configure(EntityTypeBuilder<Puja> builder)
    {
        builder.ToTable("puja", t =>
            t.HasCheckConstraint("ck_estado_puja", "estado IN ('activa', 'superada', 'ganadora')"));

        builder.HasKey(p => p.IdPuja);
        builder.Property(p => p.IdPuja).HasColumnName("id_puja");
        builder.Property(p => p.IdSubasta).HasColumnName("id_subasta");
        builder.Property(p => p.IdComprador).HasColumnName("id_comprador");
        builder.Property(p => p.Monto).HasColumnName("monto").HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(p => p.Estado).HasColumnName("estado").HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.EstadoPuja.Activa)
            .HasConversion(v => ConversionesDeEnum.EstadoPujaA(v), v => ConversionesDeEnum.EstadoPujaDe(v));
        builder.Property(p => p.Fecha).HasColumnName("fecha").IsRequired();

        builder.HasIndex(p => p.IdSubasta);
        builder.HasIndex(p => p.IdComprador);

        builder.HasOne(p => p.Subasta)
            .WithMany(s => s.Pujas)
            .HasForeignKey(p => p.IdSubasta)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Comprador)
            .WithMany(c => c.Pujas)
            .HasForeignKey(p => p.IdComprador)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
