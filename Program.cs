using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SecureAuth.Data;
using SecureAuth.Models;
using SecureAuth.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(BuildConnectionString(builder.Configuration)));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(1);
        options.SlidingExpiration = true;
    });

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddTransient<IEmailService, EmailService>();

var app = builder.Build();

// Aplicar migraciones y sembrar datos de prueba al iniciar
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.Migrate();

    if (!context.Usuarios.Any(u => u.Email == "admin@demo.com"))
    {
        context.Usuarios.Add(new Usuario
        {
            Dni = "12345678",
            Email = "admin@demo.com",
            PasswordHash = AuthService.HashearPassword("Admin123"),
            Nombre = "Administrador",
            FechaCreacion = DateTime.UtcNow
        });
    }

    if (!context.Usuarios.Any(u => u.Email == "july@demo.com"))
    {
        context.Usuarios.Add(new Usuario
        {
            Dni = "87654321",
            Email = "july@demo.com",
            PasswordHash = AuthService.HashearPassword("July123"),
            Nombre = "July",
            FechaCreacion = DateTime.UtcNow
        });
    }

    context.SaveChanges();

    var adminUser = context.Usuarios.FirstOrDefault(u => u.Email == "admin@demo.com");
    if (adminUser != null && adminUser.Dni != "12345678")
        adminUser.Dni = "12345678";

    var julyUser = context.Usuarios.FirstOrDefault(u => u.Email == "july@demo.com");
    if (julyUser != null && julyUser.Dni != "87654321")
        julyUser.Dni = "87654321";

    context.SaveChanges();

    Console.WriteLine("--- USUARIOS EN BASE DE DATOS ---");
    foreach (var u in context.Usuarios.ToList())
        Console.WriteLine($"  Id={u.Id}  Email={u.Email}  Dni='{u.Dni}'  Nombre={u.Nombre}  HashLongitud={u.PasswordHash.Length}");
    Console.WriteLine("--------------------------------");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseForwardedHeaders(new ForwardedHeadersOptions
    {
        ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
    });
    app.UseHttpsRedirection();
}
app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Perfil}/{id?}")
    .WithStaticAssets();

app.Run();

static string BuildConnectionString(IConfiguration config)
{
    // Conexión por componentes individuales (recomendada para Render/Neon):
    // evita problemas al guardar caracteres como '?' y '=' en variables de entorno.
    var host = config["PGHOST"];
    if (!string.IsNullOrWhiteSpace(host))
    {
        var db = config["PGDATABASE"] ?? "neondb";
        var user = config["PGUSER"] ?? "postgres";
        var pass = config["PGPASSWORD"] ?? "";
        var ssl = config["PGSSLMODE"] ?? "Require";
        var port = config["PGPORT"] ?? "5432";

        var sb = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = int.TryParse(port, out var p) ? p : 5432,
            Database = db,
            Username = user,
            Password = pass
        };

        if (ssl.Equals("Disable", StringComparison.OrdinalIgnoreCase))
        {
            sb.SslMode = Npgsql.SslMode.Disable;
        }
        else
        {
            sb.SslMode = Npgsql.SslMode.Require;
        }

        return sb.ToString();
    }

    // Ruta por defecto: connection string completa (útil en desarrollo local).
    return config.GetConnectionString("DefaultConnection") ?? "";
}
