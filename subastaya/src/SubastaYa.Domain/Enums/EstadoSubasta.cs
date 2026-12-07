namespace SubastaYa.Domain.Enums;

/// <summary>
/// Estados de <c>subasta.estado</c> del modelo lógico 2.1.
/// Los valores se guardan en minúscula para respetar el CHECK de la base.
/// </summary>
public enum EstadoSubasta
{
    Activa,
    Vendida,
    Expirada,
    Cancelada
}
