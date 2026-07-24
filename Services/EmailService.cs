using System.Net;
using System.Net.Mail;

namespace SecureAuth.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly string? _devRedirectEmail;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _devRedirectEmail = configuration.GetValue<string?>("EmailSettings:DevRedirectEmail");
    }

    public async Task EnviarNotificacionBloqueoAsync(string nombreUsuario, string emailUsuario, string dniUsuario, DateTime bloqueadoHasta)
    {
        if (!_configuration.GetValue<bool>("EmailSettings:Enabled"))
        {
            _logger.LogInformation(
                "[EMAIL] Envio de correos deshabilitado por configuracion. " +
                "Notificacion de bloqueo para {Nombre} ({Dni}) no enviada.",
                nombreUsuario, dniUsuario);
            return;
        }

        var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "";

        if (string.IsNullOrWhiteSpace(smtpHost))
        {
            _logger.LogWarning(
                "[EMAIL-DEV] SMTP no configurado. Notificación de bloqueo para {Nombre} ({Dni}) no enviada. " +
                "Destino original: {EmailOriginal}, Destino redirigido: {DevEmail}",
                nombreUsuario, dniUsuario, emailUsuario, _devRedirectEmail ?? "(sin redirección)");
            return;
        }

        var destinoReal = string.IsNullOrEmpty(_devRedirectEmail) ? emailUsuario : _devRedirectEmail;
        var tiempoBloqueo = (bloqueadoHasta - DateTime.UtcNow).TotalMinutes;
        var minutos = Math.Max(1, (int)Math.Ceiling(tiempoBloqueo));

        var asunto = "Notificación de seguridad: Cuenta bloqueada temporalmente";

        var cuerpoHtml = $@"
<!DOCTYPE html>
<html lang=""es"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; color: #2d3748; line-height: 1.6; margin: 0; padding: 0; background-color: #f7fafc; }}
        .container {{ max-width: 600px; margin: 20px auto; background: #fff; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 12px rgba(0,0,0,0.08); }}
        .header {{ background: linear-gradient(135deg, #c53030, #9b2c2c); color: #fff; padding: 24px 30px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 20px; font-weight: 600; }}
        .header .icon {{ font-size: 36px; margin-bottom: 8px; }}
        .body {{ padding: 24px 30px; }}
        .body p {{ margin: 0 0 14px; }}
        .alert-box {{ background-color: #fff5f5; border-left: 4px solid #c53030; padding: 16px; margin: 16px 0; border-radius: 4px; }}
        .alert-box p {{ margin: 0; color: #c53030; font-weight: 600; }}
        .info-table {{ width: 100%; border-collapse: collapse; margin: 16px 0; background-color: #f7fafc; border-radius: 6px; overflow: hidden; }}
        .info-table td {{ padding: 10px 14px; border-bottom: 1px solid #e2e8f0; }}
        .info-table td:first-child {{ font-weight: 600; color: #4a5568; width: 40%; }}
        .info-table td:last-child {{ color: #2d3748; }}
        .info-table tr:last-child td {{ border-bottom: none; }}
        .divider {{ border: none; border-top: 1px solid #e2e8f0; margin: 20px 0; }}
        .footer {{ padding: 16px 30px; font-size: 12px; color: #a0aec0; text-align: center; background-color: #f7fafc; }}
        .footer .dev-notice {{ color: #d69e2e; font-weight: 600; margin-top: 6px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <div class=""icon"">&#x1F512;</div>
            <h2>Aviso de Seguridad</h2>
        </div>
        <div class=""body"">
            <p>Estimado/a <strong>{nombreUsuario}</strong>,</p>

            <p>Te informamos que se han detectado <strong>5 intentos de acceso fallidos</strong> consecutivos contra tu cuenta en el sistema.</p>

            <div class=""alert-box"">
                <p>&#x26A0; Por tu seguridad, la cuenta ha sido suspendida temporalmente por {minutos} minutos.</p>
            </div>

            <table class=""info-table"">
                <tr>
                    <td>Usuario</td>
                    <td>{nombreUsuario}</td>
                </tr>
                <tr>
                    <td>DNI</td>
                    <td>{dniUsuario}</td>
                </tr>
                <tr>
                    <td>Correo registrado</td>
                    <td>{emailUsuario}</td>
                </tr>
                <tr>
                    <td>Bloqueo hasta</td>
                    <td>{bloqueadoHasta:dd/MM/yyyy HH:mm:ss} (UTC)</td>
                </tr>
            </table>

            <hr class=""divider"">

            <p>Si no fuiste tú quien realizó estos intentos de acceso, te recomendamos ponerte en contacto con el <strong>área de soporte</strong> de inmediato para proteger tu cuenta.</p>

            <p>Si fuiste tú, deberás esperar <strong>{minutos} minutos</strong> antes de poder intentar iniciar sesión nuevamente.</p>
        </div>
        <div class=""footer"">
            <p>Este es un mensaje automático generado por el sistema de seguridad. Por favor, no respondas a este correo.</p>
            {(string.IsNullOrEmpty(_devRedirectEmail) ? "" : $@"<p class=""dev-notice"">[ENTORNO DE DESARROLLO] Este correo fue redirigido desde {emailUsuario} &rarr; {_devRedirectEmail}</p>")}
        </div>
    </div>
</body>
</html>";

        using var smtp = new SmtpClient
        {
            Host = smtpHost,
            Port = _configuration.GetValue<int>("EmailSettings:SmtpPort"),
            EnableSsl = _configuration.GetValue<bool>("EmailSettings:EnableSsl"),
            Credentials = new NetworkCredential(
                _configuration["EmailSettings:SmtpUser"] ?? "",
                _configuration["EmailSettings:SmtpPass"] ?? ""
            )
        };

        var fromEmail = _configuration["EmailSettings:FromEmail"] ?? "no-reply@demo.com";
        var fromName = _configuration["EmailSettings:FromName"] ?? "Sistema de Seguridad";

        using var mail = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = asunto,
            Body = cuerpoHtml,
            IsBodyHtml = true
        };

        mail.To.Add(destinoReal);

        await smtp.SendMailAsync(mail);

        _logger.LogInformation(
            "[EMAIL] Notificación de bloqueo enviada. Destinatario original: {EmailOriginal}, " +
            "Enviado a: {DestinoReal}, Usuario: {Nombre} ({Dni})",
            emailUsuario, destinoReal, nombreUsuario, dniUsuario);
    }
}
