using System.ComponentModel.DataAnnotations;

namespace SecureAuth.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "El número de documento es obligatorio.")]
    [Display(Name = "N° Documento")]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;
}
