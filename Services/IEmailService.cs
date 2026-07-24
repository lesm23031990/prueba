namespace SecureAuth.Services;

public interface IEmailService
{
    Task EnviarNotificacionBloqueoAsync(string nombreUsuario, string emailUsuario, string dniUsuario, DateTime bloqueadoHasta);
}
