using Microsoft.EntityFrameworkCore;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Persistencia;

/// <summary>
/// Mapea las diez tablas del modelo lógico 2.1 más la tabla técnica
/// <c>auth_credencial</c>, que guarda el hash de la contraseña del login.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Jugador> Jugadores => Set<Jugador>();
    public DbSet<Personaje> Personajes => Set<Personaje>();
    public DbSet<AuthCredencial> Credenciales => Set<AuthCredencial>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Inventario> Inventarios => Set<Inventario>();
    public DbSet<Subasta> Subastas => Set<Subasta>();
    public DbSet<Puja> Pujas => Set<Puja>();
    public DbSet<Deposito> Depositos => Set<Deposito>();
    public DbSet<Comision> Comisiones => Set<Comision>();
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();
    public DbSet<Correo> Correos => Set<Correo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // El DDL del modelo 2.1 usa TIMESTAMP (sin zona horaria). Npgsql mapea DateTime
        // a timestamptz por defecto, así que se fuerza el tipo de todas las fechas para
        // que la app y init.sql describan exactamente las mismas columnas. Las fechas
        // se generan como UTC con Kind=Unspecified en Tiempo.Ahora().
        foreach (var entidad in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var propiedad in entidad.GetProperties())
            {
                if (propiedad.ClrType == typeof(DateTime) ||
                    propiedad.ClrType == typeof(DateTime?))
                {
                    propiedad.SetColumnType("timestamp without time zone");
                }
            }
        }

        base.OnModelCreating(modelBuilder);
    }
}
