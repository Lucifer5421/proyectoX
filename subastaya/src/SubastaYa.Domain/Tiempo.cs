namespace SubastaYa.Domain;

/// <summary>
/// El modelo 2.1 usa columnas <c>TIMESTAMP</c> sin zona horaria. Npgsql rechaza
/// escribir un <see cref="DateTime"/> con Kind=Utc en ese tipo, así que todas las
/// fechas que van a la base se generan con Kind=Unspecified y se interpretan como UTC.
/// Al exponerlas por la API se vuelven a marcar como UTC para que el navegador las
/// convierta a la hora local.
/// </summary>
public static class Tiempo
{
    public static DateTime Ahora() =>
        DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public static DateTime ComoUtc(DateTime fecha) =>
        fecha.Kind == DateTimeKind.Utc
            ? fecha
            : DateTime.SpecifyKind(fecha, DateTimeKind.Utc);

    public static DateTime? ComoUtc(DateTime? fecha) =>
        fecha.HasValue ? ComoUtc(fecha.Value) : null;
}
