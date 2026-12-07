using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class DepositoConfiguration : IEntityTypeConfiguration<Deposito>
{
    public void Configure(EntityTypeBuilder<Deposito> builder)
    {
        builder.ToTable("deposito");
        builder.HasKey(d => d.IdDeposito);
        builder.Property(d => d.IdDeposito).HasColumnName("id_deposito");
        builder.Property(d => d.IdSubasta).HasColumnName("id_subasta");
        builder.Property(d => d.Monto).HasColumnName("monto").HasColumnType("numeric(10,2)").IsRequired();
        builder.Property(d => d.Pagado).HasColumnName("pagado").HasDefaultValue(false);
        builder.Property(d => d.Fecha).HasColumnName("fecha").IsRequired();

        builder.HasIndex(d => d.IdSubasta).IsUnique();
    }
}
