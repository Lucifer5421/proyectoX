using Microsoft.EntityFrameworkCore;
using SubastaYa.Domain.Entidades;

namespace SubastaYa.Infrastructure.Persistencia;

/// <summary>
/// Lecturas con <c>SELECT ... FOR UPDATE</c>. El modelo 2.1 no tiene columnas de
/// versión, así que la concurrencia se resuelve bloqueando la fila que se va a
/// modificar dentro de una transacción. Se usa ToListAsync (y no FirstOrDefault)
/// para que EF ejecute el SQL tal cual, sin envolverlo en una subconsulta.
/// </summary>
public static class ConsultasBloqueadas
{
    public static async Task<Subasta?> SubastaAsync(AppDbContext contexto, int idSubasta)
    {
        var filas = await contexto.Subastas
            .FromSqlInterpolated($"SELECT * FROM subasta WHERE id_subasta = {idSubasta} FOR UPDATE")
            .ToListAsync();

        return filas.FirstOrDefault();
    }

    public static async Task<Personaje?> PersonajeAsync(AppDbContext contexto, int idPersonaje)
    {
        var filas = await contexto.Personajes
            .FromSqlInterpolated($"SELECT * FROM personaje WHERE id_personaje = {idPersonaje} FOR UPDATE")
            .ToListAsync();

        return filas.FirstOrDefault();
    }

    public static async Task<Correo?> CorreoAsync(AppDbContext contexto, int idCorreo)
    {
        var filas = await contexto.Correos
            .FromSqlInterpolated($"SELECT * FROM correo WHERE id_correo = {idCorreo} FOR UPDATE")
            .ToListAsync();

        return filas.FirstOrDefault();
    }
}
