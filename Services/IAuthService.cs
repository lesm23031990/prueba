using SecureAuth.Models;

namespace SecureAuth.Services;

public interface IAuthService
{
    Task<(bool Exito, string Mensaje, Usuario? Usuario)> LoginAsync(LoginViewModel modelo);
}
