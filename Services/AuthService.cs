using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SecureAuth.Data;
using SecureAuth.Models;

namespace SecureAuth.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly bool _isDevelopment;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;
    private const int MaxIntentosFallidos = 5;
    private int BloqueoSegundos => _isDevelopment ? 30 : 900; // dev: 30s para probar | prod: 15 min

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
                usuario.BloqueadoHasta = DateTime.UtcNow.AddSeconds(BloqueoSegundos);
                await _context.SaveChangesAsync();

                await _emailService.EnviarNotificacionBloqueoAsync(
                    usuario.Nombre, usuario.Email, usuario.Dni, usuario.BloqueadoHasta.Value);

                var minutosRestantes = (int)Math.Round(BloqueoSegundos / 60m);
                return (false, minutosRestantes > 0
                        ? $"Demasiados intentos fallidos. Intenta de nuevo en {minutosRestantes} minutos."
                        : $"Demasiados intentos fallidos. Intenta de nuevo en {BloqueoSegundos} segundos.",
                    usuario);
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
