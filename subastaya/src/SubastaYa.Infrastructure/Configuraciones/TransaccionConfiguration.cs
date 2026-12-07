using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class TransaccionConfiguration : IEntityTypeConfiguration<Transaccion>
{
    public void Configure(EntityTypeBuilder<Transaccion> builder)
    {
        builder.ToTable("transaccion", t =>
            t.HasCheckConstraint("ck_tipo_transaccion", "tipo IN ('puja_ganadora', 'compra_directa')"));

        builder.HasKey(t => t.IdTransaccion);
        builder.Property(t => t.IdTransaccion).HasColumnName("id_transaccion");
        builder.Property(t => t.IdSubasta).HasColumnName("id_subasta");
        builder.Property(t => t.IdComprador).HasColumnName("id_comprador");
        builder.Property(t => t.Monto).HasColumnName("monto").HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(t => t.Tipo).HasColumnName("tipo").HasMaxLength(20)
            .HasConversion(v => ConversionesDeEnum.TipoTransaccionA(v), v => ConversionesDeEnum.TipoTransaccionDe(v));
        builder.Property(t => t.Fecha).HasColumnName("fecha").IsRequired();

        builder.HasIndex(t => t.IdSubasta).IsUnique();

        builder.HasOne(t => t.Comprador)
            .WithMany(p => p.Compras)
            .HasForeignKey(t => t.IdComprador)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
