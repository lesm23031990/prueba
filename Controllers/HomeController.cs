using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureAuth.Models;

namespace SecureAuth.Controllers;

[Authorize]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        var nombre = User.Identity?.Name ?? "Usuario";
        ViewBag.Nombre = nombre;
        ViewBag.Email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        return View();
    }

    public IActionResult Perfil()
    {
        ViewBag.Nombre = User.Identity?.Name ?? "Usuario";
        ViewBag.Email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
