using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using prueba.Data;
using prueba.Models;

namespace prueba.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly bool _isDevelopment;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;
    private const int MaxIntentosFallidos = 5;
    private int BloqueoMinutos => _isDevelopment ? 1 : 15;

    public AuthService(AppDbContext context, IWebHostEnvironment env, IEmailService emailService, ILogger<AuthService> logger)
    {
        _context = context;
        _isDevelopment = env.IsDevelopment();
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<(bool Exito, string Mensaje, Usuario? Usuario)> LoginAsync(LoginViewModel modelo)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Dni == modelo.Usuario);

        if (usuario == null)
        {
            return (false, "Credenciales inválidas. Verifica tus datos e intenta de nuevo.", null);
        }

        if (usuario.BloqueadoHasta.HasValue && usuario.BloqueadoHasta > DateTime.UtcNow)
        {
            var minutosRestantes = (int)(usuario.BloqueadoHasta.Value - DateTime.UtcNow).TotalMinutes;
            return (false, $"Demasiados intentos fallidos. Intenta de nuevo en {minutosRestantes} minutos.", null);
        }

        if (usuario.BloqueadoHasta.HasValue && usuario.BloqueadoHasta <= DateTime.UtcNow)
        {
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;
        }

        if (!VerificarPassword(modelo.Password, usuario.PasswordHash))
        {
            usuario.IntentosFallidos++;

            if (usuario.IntentosFallidos >= MaxIntentosFallidos)
            {
                usuario.BloqueadoHasta = DateTime.UtcNow.AddMinutes(BloqueoMinutos);
                await _context.SaveChangesAsync();

                var nombre = usuario.Nombre;
                var email = usuario.Email;
                var dni = usuario.Dni;
                var bloqueadoHasta = usuario.BloqueadoHasta.Value;

                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.EnviarNotificacionBloqueoAsync(nombre, email, dni, bloqueadoHasta);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error al enviar notificación de bloqueo para DNI {Dni}", dni);
                    }
                });

                return (false, $"Demasiados intentos fallidos. Intenta de nuevo en {BloqueoMinutos} minutos.", null);
            }

            await _context.SaveChangesAsync();
            return (false, "Credenciales inválidas. Verifica tus datos e intenta de nuevo.", null);
        }

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await _context.SaveChangesAsync();

        return (true, "Inicio de sesión exitoso.", usuario);
    }

    public static string HashearPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            100000,
            HashAlgorithmName.SHA256,
            32
        );

        var resultado = new byte[48];
        Buffer.BlockCopy(salt, 0, resultado, 0, 16);
        Buffer.BlockCopy(hash, 0, resultado, 16, 32);

        return Convert.ToBase64String(resultado);
    }

    private static bool VerificarPassword(string password, string passwordHash)
    {
        var hashCompleto = Convert.FromBase64String(passwordHash);
        if (hashCompleto.Length != 48) return false;

        var salt = new byte[16];
        Buffer.BlockCopy(hashCompleto, 0, salt, 0, 16);

        var hashAlmacenado = new byte[32];
        Buffer.BlockCopy(hashCompleto, 16, hashAlmacenado, 0, 32);

        var hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            100000,
            HashAlgorithmName.SHA256,
            32
        );

        return CryptographicOperations.FixedTimeEquals(hashAlmacenado, hashCalculado);
    }
}
