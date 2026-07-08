using prueba.Models;

namespace prueba.Services;

public interface IAuthService
{
    Task<(bool Exito, string Mensaje, Usuario? Usuario)> LoginAsync(LoginViewModel modelo);
}
