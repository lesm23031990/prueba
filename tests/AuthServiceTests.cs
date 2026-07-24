using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using SecureAuth.Data;
using SecureAuth.Models;
using SecureAuth.Services;
using Xunit;

namespace SecureAuth.Tests;

public class AuthServiceTests
{
    private AppDbContext CrearContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private AuthService CrearService(AppDbContext ctx, out MockEmailService email, out ILogger<AuthService> logger)
    {
        var env = new MockWebHostEnvironment(isDevelopment: true);
        email = new MockEmailService();
        logger = LoggerFactory.Create(b => { }).CreateLogger<AuthService>();
        return new AuthService(ctx, env, email, logger);
    }

    private Usuario CrearUsuario(string dni = "12345678", string password = "Admin123")
    {
        return new Usuario
        {
            Dni = dni,
            Email = $"{dni}@demo.com",
            PasswordHash = AuthService.HashearPassword(password),
            Nombre = "Test User",
            FechaCreacion = DateTime.UtcNow
        };
    }

    [Fact]
    public async Task LoginAsync_UsuarioNoExiste_RetornaFalse()
    {
        using var ctx = CrearContext();
        var service = CrearService(ctx, out _, out _);
        var model = new LoginViewModel { Usuario = "99999999", Password = "Admin123" };

        var (exito, mensaje, usuario) = await service.LoginAsync(model);

        Assert.False(exito);
        Assert.Contains("Credenciales inválidas", mensaje);
        Assert.Null(usuario);
    }

    [Fact]
    public async Task LoginAsync_ContrasenaIncorrecta_IncrementaIntentos()
    {
        using var ctx = CrearContext();
        ctx.Usuarios.Add(CrearUsuario());
        await ctx.SaveChangesAsync();

        var service = CrearService(ctx, out _, out _);
        var model = new LoginViewModel { Usuario = "12345678", Password = "wrong" };

        var (exito, _, _) = await service.LoginAsync(model);

        Assert.False(exito);
        Assert.Equal(1, ctx.Usuarios.Single().IntentosFallidos);
    }

    [Fact]
    public async Task LoginAsync_5IntentosFallidos_BloqueaCuenta()
    {
        using var ctx = CrearContext();
        var user = CrearUsuario();
        user.IntentosFallidos = 4;
        ctx.Usuarios.Add(user);
        await ctx.SaveChangesAsync();

        var service = CrearService(ctx, out var email, out _);
        var model = new LoginViewModel { Usuario = "12345678", Password = "wrong" };

        var (exito, mensaje, _) = await service.LoginAsync(model);

        Assert.False(exito);
        Assert.Contains("Demasiados intentos fallidos", mensaje);
        Assert.True(ctx.Usuarios.Single().BloqueadoHasta > DateTime.UtcNow);
        Assert.True(email.NotificacionEnviada);
    }

    [Fact]
    public async Task LoginAsync_CuentaBloqueada_Rechaza()
    {
        using var ctx = CrearContext();
        var user = CrearUsuario();
        user.BloqueadoHasta = DateTime.UtcNow.AddMinutes(15);
        ctx.Usuarios.Add(user);
        await ctx.SaveChangesAsync();

        var service = CrearService(ctx, out _, out _);
        var model = new LoginViewModel { Usuario = "12345678", Password = "Admin123" };

        var (exito, mensaje, _) = await service.LoginAsync(model);

        Assert.False(exito);
        Assert.Contains("Demasiados intentos fallidos", mensaje);
    }

    [Fact]
    public async Task LoginAsync_BloqueoExpirado_ReiniciaIntentos()
    {
        using var ctx = CrearContext();
        var user = CrearUsuario();
        user.BloqueadoHasta = DateTime.UtcNow.AddMinutes(-1);
        user.IntentosFallidos = 5;
        ctx.Usuarios.Add(user);
        await ctx.SaveChangesAsync();

        var service = CrearService(ctx, out _, out _);
        var model = new LoginViewModel { Usuario = "12345678", Password = "Admin123" };

        var (exito, _, _) = await service.LoginAsync(model);

        Assert.True(exito);
        Assert.Equal(0, ctx.Usuarios.Single().IntentosFallidos);
        Assert.Null(ctx.Usuarios.Single().BloqueadoHasta);
    }

    [Fact]
    public async Task LoginAsync_Exitoso_ReiniciaIntentos()
    {
        using var ctx = CrearContext();
        var user = CrearUsuario();
        user.IntentosFallidos = 2;
        ctx.Usuarios.Add(user);
        await ctx.SaveChangesAsync();

        var service = CrearService(ctx, out _, out _);
        var model = new LoginViewModel { Usuario = "12345678", Password = "Admin123" };

        var (exito, mensaje, usuario) = await service.LoginAsync(model);

        Assert.True(exito);
        Assert.Equal("Inicio de sesión exitoso.", mensaje);
        Assert.NotNull(usuario);
        Assert.Equal(0, ctx.Usuarios.Single().IntentosFallidos);
    }

    [Fact]
    public void HashearPassword_CreaHashValido()
    {
        var password = "MiPass123";
        var hash = AuthService.HashearPassword(password);

        Assert.NotNull(hash);
        Assert.Equal(64, hash.Length);
    }

    [Fact]
    public async Task LoginAsync_5IntentosFallidos_EnviaEmail()
    {
        using var ctx = CrearContext();
        var user = CrearUsuario();
        ctx.Usuarios.Add(user);
        await ctx.SaveChangesAsync();

        var service = CrearService(ctx, out var email, out _);

        for (int i = 0; i < 5; i++)
        {
            var model = new LoginViewModel { Usuario = "12345678", Password = "wrong" };
            await service.LoginAsync(model);
        }

        Assert.True(email.NotificacionEnviada);
        Assert.Equal("Test User", email.UltimoNombre);
        Assert.Equal("12345678@demo.com", email.UltimoEmail);
        Assert.Equal("12345678", email.UltimoDni);
    }
}

public class MockWebHostEnvironment : IWebHostEnvironment
{
    public MockWebHostEnvironment(bool isDevelopment = true)
    {
        EnvironmentName = isDevelopment ? "Development" : "Production";
    }
    public string EnvironmentName { get; set; }
    public string ApplicationName { get; set; } = "SecureAuth";
    public string WebRootPath { get; set; } = ".";
    public string ContentRootPath { get; set; } = ".";
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}

public class MockEmailService : IEmailService
{
    public bool NotificacionEnviada { get; private set; }
    public string? UltimoNombre { get; private set; }
    public string? UltimoEmail { get; private set; }
    public string? UltimoDni { get; private set; }

    public Task EnviarNotificacionBloqueoAsync(string nombreUsuario, string emailUsuario, string dniUsuario, DateTime bloqueadoHasta)
    {
        NotificacionEnviada = true;
        UltimoNombre = nombreUsuario;
        UltimoEmail = emailUsuario;
        UltimoDni = dniUsuario;
        return Task.CompletedTask;
    }
}
