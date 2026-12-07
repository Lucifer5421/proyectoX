using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Configuraciones;

public class PersonajeConfiguration : IEntityTypeConfiguration<Personaje>
{
    public void Configure(EntityTypeBuilder<Personaje> builder)
    {
        builder.ToTable("personaje", t =>
            t.HasCheckConstraint("ck_personaje_nivel_oro", "nivel >= 1 AND oro >= 0"));

        builder.HasKey(p => p.IdPersonaje);
        builder.Property(p => p.IdPersonaje).HasColumnName("id_personaje");
        builder.Property(p => p.IdJugador).HasColumnName("id_jugador");
        builder.Property(p => p.Nombre).HasColumnName("nombre").HasMaxLength(64).IsRequired();
        builder.Property(p => p.Nivel).HasColumnName("nivel").HasDefaultValue(1);
        builder.Property(p => p.Clase).HasColumnName("clase").HasMaxLength(30);
        builder.Property(p => p.Oro).HasColumnName("oro").HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        builder.Property(p => p.WowGuid).HasColumnName("wow_guid");

        builder.HasIndex(p => p.IdJugador);
        builder.HasIndex(p => p.Nombre).IsUnique();
        builder.HasIndex(p => p.WowGuid).IsUnique();

        builder.HasOne(p => p.Jugador)
            .WithMany(j => j.Personajes)
            .HasForeignKey(p => p.IdJugador)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
