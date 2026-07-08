using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prueba.Data;
using prueba.Models;
using prueba.Services;

namespace prueba.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<AccountController> _logger;
    private readonly IAuthService _authService;

    public AccountController(AppDbContext context, ILogger<AccountController> logger, IAuthService authService)
    {
        _context = context;
        _logger = logger;
        _authService = authService;
    }

    [HttpGet]
    public async Task<IActionResult> Welcome(int id)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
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
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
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

        try
        {
            var (exito, mensaje, usuario) = await _authService.LoginAsync(modelo);

            if (exito && usuario is not null)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Name, usuario.Nombre),
                    new Claim(ClaimTypes.Email, usuario.Email)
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
                return RedirectToAction("Index", "Home");
            }

            if (mensaje.Contains("bloqueado", StringComparison.OrdinalIgnoreCase) ||
                mensaje.Contains("bloqueo", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("", mensaje);
            }
            else
            {
                _logger.LogWarning("Login fallido para DNI {Dni}. Mensaje del servicio: {Mensaje}", modelo.Usuario, mensaje);
                ModelState.AddModelError("Usuario", "Usuario incorrecto");
                ModelState.AddModelError("Password", "Contraseña incorrecta");
            }

            return View(modelo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al iniciar sesión para DNI {Dni}", modelo.Usuario);
            ModelState.AddModelError("", "Ocurrió un error al procesar la solicitud. Intenta de nuevo.");
            return View(modelo);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}
