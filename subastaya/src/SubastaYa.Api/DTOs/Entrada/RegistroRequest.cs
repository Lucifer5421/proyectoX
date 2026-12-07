using System.ComponentModel.DataAnnotations;

namespace SubastaYa.Api.DTOs.Entrada;

/// <summary>
/// Alta de una cuenta: crea el jugador, su primer personaje y la credencial de login.
/// El personaje es el dueño del oro, el inventario y las subastas.
/// </summary>
public class RegistroRequest
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    [MaxLength(128)]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "El nombre de la cuenta es obligatorio.")]
    [MaxLength(64)]
    public string Nombre { get; set; } = null!;

    [Required(ErrorMessage = "El nombre del personaje es obligatorio.")]
    [MaxLength(64)]
    public string NombrePersonaje { get; set; } = null!;

    [Range(1, 80, ErrorMessage = "El nivel debe estar entre 1 y 80.")]
    public int Nivel { get; set; } = 1;

    [MaxLength(30)]
    public string? Clase { get; set; }
}
