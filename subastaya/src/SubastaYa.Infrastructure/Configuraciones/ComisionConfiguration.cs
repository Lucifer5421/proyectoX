using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class ComisionConfiguration : IEntityTypeConfiguration<Comision>
{
    public void Configure(EntityTypeBuilder<Comision> builder)
    {
        builder.ToTable("comision");
        builder.HasKey(c => c.IdComision);
        builder.Property(c => c.IdComision).HasColumnName("id_comision");
        builder.Property(c => c.IdSubasta).HasColumnName("id_subasta");
        builder.Property(c => c.Porcentaje).HasColumnName("porcentaje").HasColumnType("numeric(5,2)").IsRequired();
        builder.Property(c => c.Monto).HasColumnName("monto").HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(c => c.Fecha).HasColumnName("fecha").IsRequired();

        builder.HasIndex(c => c.IdSubasta).IsUnique();
    }
}
