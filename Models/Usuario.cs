using System.ComponentModel.DataAnnotations;

namespace SecureAuth.Models;

public class Usuario
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El DNI es obligatorio.")]
    [MaxLength(8)]
    public string Dni { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El formato del correo electrónico no es válido.")]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public int IntentosFallidos { get; set; } = 0;

    public DateTime? BloqueadoHasta { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
}
