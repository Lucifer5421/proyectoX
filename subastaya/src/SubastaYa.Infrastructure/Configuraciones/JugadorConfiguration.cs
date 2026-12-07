using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class JugadorConfiguration : IEntityTypeConfiguration<Jugador>
{
    public void Configure(EntityTypeBuilder<Jugador> builder)
    {
        builder.ToTable("jugador");
        builder.HasKey(j => j.IdJugador);
        builder.Property(j => j.IdJugador).HasColumnName("id_jugador");
        builder.Property(j => j.Nombre).HasColumnName("nombre").HasMaxLength(64).IsRequired();
        builder.Property(j => j.Email).HasColumnName("email").HasMaxLength(128).IsRequired();
        builder.Property(j => j.FechaRegistro).HasColumnName("fecha_registro").IsRequired();
        builder.Property(j => j.WowAccountId).HasColumnName("wow_account_id");

        builder.HasIndex(j => j.Email).IsUnique();
        builder.HasIndex(j => j.WowAccountId).IsUnique();

        builder.HasOne(j => j.Credencial)
            .WithOne(c => c.Jugador)
            .HasForeignKey<AuthCredencial>(c => c.IdJugador)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
