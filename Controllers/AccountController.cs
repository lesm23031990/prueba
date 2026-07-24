using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureAuth.Data;
using SecureAuth.Models;
using SecureAuth.Services;

namespace SecureAuth.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<AccountController> _logger;
    private readonly IAuthService _authService;
    private readonly IWebHostEnvironment _env;

    public AccountController(AppDbContext context, ILogger<AccountController> logger, IAuthService authService, IWebHostEnvironment env)
    {
        _context = context;
        _logger = logger;
        _authService = authService;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Welcome(int id)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Perfil", "Home");
        }

        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null)
        {
            return NotFound();
        }

        var model = new WelcomeViewModel
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? expired)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Perfil", "Home");
        }

        if (!string.IsNullOrEmpty(expired))
        {
            ViewData["SessionExpired"] = true;
        }

        var dniBloqueado = HttpContext.Session.GetString("DniBloqueado");
        if (!string.IsNullOrEmpty(dniBloqueado))
        {
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Dni == dniBloqueado);
            if (usuario?.BloqueadoHasta > DateTime.UtcNow)
            {
                return RedirectToAction("Bloqueado");
            }

            HttpContext.Session.Remove("DniBloqueado");
        }

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        string sessionKey = $"LoginAttempts_{modelo.Usuario}";
        int? sessionAttempts = HttpContext.Session.GetInt32(sessionKey);

        var usuarioDb = await _context.Usuarios.FirstOrDefaultAsync(u => u.Dni == modelo.Usuario);

        int intentos;
        if (sessionAttempts.HasValue)
        {
            intentos = sessionAttempts.Value;
        }
        else if (usuarioDb?.IntentosFallidos > 0)
        {
            intentos = usuarioDb.IntentosFallidos;
            HttpContext.Session.SetInt32(sessionKey, intentos);
        }
        else
        {
            intentos = 0;
        }

        if (usuarioDb?.BloqueadoHasta > DateTime.UtcNow)
        {
            HttpContext.Session.SetString("DniBloqueado", modelo.Usuario);
            return RedirectToAction("Bloqueado");
        }

        if (intentos >= 5)
        {
            if (usuarioDb?.BloqueadoHasta > DateTime.UtcNow)
            {
                HttpContext.Session.SetString("DniBloqueado", modelo.Usuario);
                return RedirectToAction("Bloqueado");
            }

            HttpContext.Session.Remove(sessionKey);
            intentos = 0;

            if (usuarioDb != null && usuarioDb.IntentosFallidos >= 5)
            {
                usuarioDb.IntentosFallidos = 0;
                usuarioDb.BloqueadoHasta = null;
                await _context.SaveChangesAsync();
            }
        }

        try
        {
            var (exito, mensaje, usuario) = await _authService.LoginAsync(modelo);

            if (exito && usuario is not null)
            {
                HttpContext.Session.Remove(sessionKey);
                HttpContext.Session.Remove("DniBloqueado");

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Name, usuario.Nombre),
                    new Claim(ClaimTypes.Email, usuario.Email),
                    new Claim("Rol", "Usuario")
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    new AuthenticationProperties
                    {
                        IsPersistent = false,
                        ExpiresUtc = DateTime.UtcNow.AddDays(1)
                    });

                _logger.LogInformation("Inicio de sesión exitoso para DNI {Dni}", modelo.Usuario);
return RedirectToAction("Perfil", "Home");
            }

            intentos++;
            HttpContext.Session.SetInt32(sessionKey, intentos);

            if (intentos >= 5)
            {
                HttpContext.Session.SetString("DniBloqueado", modelo.Usuario);
                return RedirectToAction("Bloqueado");
            }

            if (intentos == 3)
            {
                ViewData["WarningMessage"] = "Advertencia: Lleva 3 intentos fallidos. Al 5to intento incorrecto su acceso será suspendido.";
            }
            else if (intentos == 4)
            {
                ViewData["WarningMessage"] = "Última Advertencia: Lleva 4 intentos fallidos. El próximo intento incorrecto bloqueará su usuario del sistema.";
            }

            _logger.LogWarning("Login fallido para DNI {Dni}. Intento {Intento} de 5.", modelo.Usuario, intentos);

            ModelState.AddModelError("Usuario", "Usuario incorrecto");
            ModelState.AddModelError("Password", "Contraseña incorrecta");

            return View(modelo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al iniciar sesión para DNI {Dni}", modelo.Usuario);
            ModelState.AddModelError("", "Ocurrió un error al procesar la solicitud. Intenta de nuevo.");
            return View(modelo);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Bloqueado()
    {
        ViewData["IsDevelopment"] = _env.IsDevelopment();

        var dni = HttpContext.Session.GetString("DniBloqueado");

        if (!string.IsNullOrEmpty(dni))
        {
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Dni == dni);
            if (usuario?.BloqueadoHasta > DateTime.UtcNow)
            {
                ViewData["TiempoRestante"] = (int)(usuario.BloqueadoHasta.Value - DateTime.UtcNow).TotalSeconds;
            }
            else
            {
                HttpContext.Session.Remove("DniBloqueado");
            }
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> ExtenderSesion()
    {
        var authResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (!authResult.Succeeded || authResult.Principal == null)
        {
            return Unauthorized();
        }

        var principal = authResult.Principal;
        var identity = principal.Identity as ClaimsIdentity;

        if (identity == null || !identity.IsAuthenticated)
        {
            return Unauthorized();
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTime.UtcNow.AddDays(1)
            });

        return Json(new { exito = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}
