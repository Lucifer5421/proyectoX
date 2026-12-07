using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class AuthCredencialConfiguration : IEntityTypeConfiguration<AuthCredencial>
{
    public void Configure(EntityTypeBuilder<AuthCredencial> builder)
    {
        builder.ToTable("auth_credencial");
        builder.HasKey(c => c.IdCredencial);
        builder.Property(c => c.IdCredencial).HasColumnName("id_credencial");
        builder.Property(c => c.IdJugador).HasColumnName("id_jugador");
        builder.Property(c => c.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
        builder.Property(c => c.FechaActualizacion).HasColumnName("fecha_actualizacion").IsRequired();

        builder.HasIndex(c => c.IdJugador).IsUnique();
    }
}
