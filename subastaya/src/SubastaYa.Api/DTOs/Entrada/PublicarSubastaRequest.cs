using System.ComponentModel.DataAnnotations;

namespace SubastaYa.Api.DTOs.Entrada;

public class PublicarSubastaRequest : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Elegí un ítem del inventario.")]
    public int IdItem { get; set; }

    [Range(1, 1000, ErrorMessage = "La cantidad debe estar entre 1 y 1000.")]
    public int Cantidad { get; set; } = 1;

    [Range(typeof(decimal), "0.01", "999999999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El precio de salida debe ser mayor a cero.")]
    public decimal PrecioSalida { get; set; }

    [Range(typeof(decimal), "0.01", "999999999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El precio de compra directa debe ser mayor a cero.")]
    public decimal? PrecioCompraDirecta { get; set; }

    [Range(1, 24, ErrorMessage = "La duración debe ser de 2, 8 o 24 horas.")]
    public int DuracionHoras { get; set; } = 24;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (decimal.Round(PrecioSalida, 2) != PrecioSalida)
        {
            yield return new ValidationResult(
                "El precio de salida no puede tener más de dos decimales.",
                new[] { nameof(PrecioSalida) });
        }

        if (PrecioCompraDirecta.HasValue)
        {
            if (decimal.Round(PrecioCompraDirecta.Value, 2) != PrecioCompraDirecta.Value)
            {
                yield return new ValidationResult(
                    "El precio de compra directa no puede tener más de dos decimales.",
                    new[] { nameof(PrecioCompraDirecta) });
            }

            if (PrecioCompraDirecta.Value <= PrecioSalida)
            {
                yield return new ValidationResult(
                    "La compra directa debe ser mayor que el precio de salida.",
                    new[] { nameof(PrecioCompraDirecta) });
            }
        }

        if (!Domain.ReglasSubasta.DuracionesPermitidas.Contains(DuracionHoras))
        {
            yield return new ValidationResult(
                "La duración solo puede ser de 2, 8 o 24 horas.",
                new[] { nameof(DuracionHoras) });
        }
    }
}
