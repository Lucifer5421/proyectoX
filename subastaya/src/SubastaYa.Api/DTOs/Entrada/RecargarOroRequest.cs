using System.ComponentModel.DataAnnotations;

namespace SubastaYa.Api.DTOs.Entrada;

/// <summary>
/// Recarga simulada de oro. No forma parte del modelo 2.1: el oro real llega por
/// correo al vender o al cobrar una subasta. Este endpoint existe para poder probar
/// el flujo sin depender de la integración con AzerothCore.
/// </summary>
public class RecargarOroRequest : IValidatableObject
{
    [Range(typeof(decimal), "0.01", "1000000000",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El monto debe ser mayor a cero y no superar 1.000.000.000.")]
    public decimal Monto { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
    {
        if (decimal.Round(Monto, 2) != Monto)
        {
            yield return new ValidationResult(
                "El monto no puede tener más de dos decimales.",
                new[] { nameof(Monto) });
        }
    }
}
