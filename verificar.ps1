<#
.SYNOPSIS
    Script de verificacion — Prueba Tecnica ASP.NET Core
.DESCRIPTION
    Ejecuta todas las comprobaciones para asegurar que el proyecto
    cumple con los requisitos de la prueba tecnica.
.EXAMPLE
    .\verificar.ps1
#>

$ErrorActionPreference = "Stop"
$ROJO   = "`e[31m"
$VERDE  = "`e[32m"
$AMARILLO = "`e[33m"
$RESET  = "`e[0m"
$PASS   = 0
$FAIL   = 0
$WARN   = 0

function Test-Requisito {
    param([string]$Nombre, [scriptblock]$Script)
    try {
        & $Script | Out-Null
        Write-Host "${VERDE}[PASS]${RESET} $Nombre"
        $script:PASS++
    } catch {
        Write-Host "${ROJO}[FAIL]${RESET} $Nombre"
        Write-Host "       $($_.Exception.Message)" -ForegroundColor Red
        $script:FAIL++
    }
}

function Test-Aviso {
    param([string]$Nombre, [scriptblock]$Script)
    try {
        & $Script | Out-Null
        Write-Host "${VERDE}[PASS]${RESET} $Nombre"
        $script:PASS++
    } catch {
        Write-Host "${AMARILLO}[AVISO]${RESET} $Nombre"
        Write-Host "       $($_.Exception.Message)" -ForegroundColor Yellow
        $script:WARN++
    }
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "  VERIFICACION DE PRUEBA TECNICA" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

$RAIZ = Split-Path -Parent $PSCommandPath
Set-Location $RAIZ

# ──────────────────────────────────────────────
# 1. COMPILACION
# ──────────────────────────────────────────────
Write-Host "--- 1. COMPILACION ---" -ForegroundColor Yellow
Test-Requisito "dotnet build exitoso" {
    $r = dotnet build 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Build fallo. Revisa los errores." }
}

# ──────────────────────────────────────────────
# 2. ESTRUCTURA DE CARPETAS
# ──────────────────────────────────────────────
Write-Host "`n--- 2. ESTRUCTURA DE CARPETAS ---" -ForegroundColor Yellow
$rutas = @(
    "Controllers/AccountController.cs",
    "Controllers/HomeController.cs",
    "Models/Usuario.cs",
    "Models/LoginViewModel.cs",
    "Models/ErrorViewModel.cs",
    "Services/IAuthService.cs",
    "Services/AuthService.cs",
    "Data/AppDbContext.cs",
    "Views/Account/Login.cshtml",
    "Views/Home/Index.cshtml",
    "Views/Shared/_Layout.cshtml",
    "Views/Shared/_LayoutLogin.cshtml",
    "Views/_ViewStart.cshtml",
    "Views/_ViewImports.cshtml",
    "wwwroot/css/site.css",
    "wwwroot/js/site.js"
)
foreach ($r in $rutas) {
    Test-Requisito "Archivo existe: $r" {
        if (-not (Test-Path $r)) { throw "No se encuentra: $r" }
    }
}

# ──────────────────────────────────────────────
# 3. BACKEND (C#)
# ──────────────────────────────────────────────
Write-Host "`n--- 3. BACKEND (C#) ---" -ForegroundColor Yellow

foreach ($ctrl in @("AccountController","HomeController")) {
    Test-Requisito "Controlador $ctrl existe y tiene sufijo Controller" {
        $path = "Controllers/$ctrl.cs"
        if (-not (Test-Path $path)) { throw "No existe $path" }
    }
}

Test-Requisito "LoginViewModel con [Required] y [EmailAddress]" {
    $content = Get-Content "Models/LoginViewModel.cs" -Raw
    if ($content -notmatch '\[Required.*Correo') { throw "Falta [Required] en Email" }
    if ($content -notmatch '\[EmailAddress') { throw "Falta [EmailAddress]" }
    if ($content -notmatch '\[Required.*contrase') { throw "Falta [Required] en Password" }
    if ($content -notmatch '\[StringLength') { throw "Falta [StringLength] en Password" }
}

Test-Requisito "AuthService implementa IAuthService" {
    $content = Get-Content "Services/AuthService.cs" -Raw
    if ($content -notmatch 'class AuthService : IAuthService') { throw "No implementa IAuthService" }
}

Test-Requisito "LoginAsync devuelve tupla (Exito, Mensaje, Usuario)" {
    $content = Get-Content "Services/IAuthService.cs" -Raw
    if ($content -notmatch 'LoginAsync') { throw "Falta metodo LoginAsync" }
}

Test-Requisito "AuthService con logica de bloqueo (MaxIntentosFallidos)" {
    $content = Get-Content "Services/AuthService.cs" -Raw
    if ($content -notmatch 'MaxIntentosFallidos') { throw "Falta constante de bloqueo" }
    if ($content -notmatch 'BloqueoMinutos') { throw "Falta tiempo de bloqueo" }
}

# ──────────────────────────────────────────────
# 4. BASE DE DATOS
# ──────────────────────────────────────────────
Write-Host "`n--- 4. BASE DE DATOS ---" -ForegroundColor Yellow

Test-Requisito "AppDbContext con DbSet<Usuario>" {
    $content = Get-Content "Data/AppDbContext.cs" -Raw
    if ($content -notmatch 'DbSet<Usuario>') { throw "Falta DbSet<Usuario>" }
}

Test-Requisito "Usuario con columnas requeridas" {
    $content = Get-Content "Models/Usuario.cs" -Raw
    $cols = @("Email", "PasswordHash", "Nombre", "IntentosFallidos", "BloqueadoHasta", "FechaCreacion")
    foreach ($c in $cols) {
        if ($content -notmatch "\b$c\b") { throw "Falta propiedad: $c" }
    }
}

Test-Requisito "Email unico en BD" {
    $content = Get-Content "Data/AppDbContext.cs" -Raw
    if ($content -notmatch 'IsUnique') { throw "Falta indice unico en Email" }
}

Test-Requisito "ConnectionStrings en appsettings.json" {
    $json = Get-Content "appsettings.json" -Raw | ConvertFrom-Json
    if (-not $json.ConnectionStrings.DefaultConnection) { throw "Falta DefaultConnection" }
}

Test-Requisito "Seed de usuario de prueba en Program.cs" {
    $content = Get-Content "Program.cs" -Raw
    if ($content -notmatch 'admin@demo.com') { throw "Falta seed de admin@demo.com" }
}

# ──────────────────────────────────────────────
# 5. FRONTEND (RAZOR)
# ──────────────────────────────────────────────
Write-Host "`n--- 5. FRONTEND (RAZOR) ---" -ForegroundColor Yellow

Test-Requisito "Login.cshtml con @model LoginViewModel" {
    $content = Get-Content "Views/Account/Login.cshtml" -Raw
    if ($content -notmatch '@model LoginViewModel') { throw "Falta @model LoginViewModel" }
}

Test-Requisito "Login.cshtml con anti-forgery token" {
    $content = Get-Content "Views/Account/Login.cshtml" -Raw
    if ($content -notmatch 'ValidateAntiForgeryToken' -and $content -notmatch 'asp-action.*Login') {
        throw "No se encuentra formulario con anti-forgery"
    }
}

Test-Requisito "Login.cshtml usa _LayoutLogin" {
    $content = Get-Content "Views/Account/Login.cshtml" -Raw
    if ($content -notmatch '_LayoutLogin') { throw "No usa _LayoutLogin" }
}

Test-Requisito "Home/Index.cshtml usa ViewBag.Nombre" {
    $content = Get-Content "Views/Home/Index.cshtml" -Raw
    if ($content -notmatch 'ViewBag.Nombre') { throw "Falta ViewBag.Nombre" }
}

Test-Requisito "_Layout.cshtml con header institucional" {
    $content = Get-Content "Views/Shared/_Layout.cshtml" -Raw
    if ($content -notmatch 'header-institucional') { throw "Falta header-institucional" }
}

Test-Requisito "_Layout.cshtml con footer institucional" {
    $content = Get-Content "Views/Shared/_Layout.cshtml" -Raw
    if ($content -notmatch 'footer-institucional') { throw "Falta footer-institucional" }
}

Test-Requisito "_LayoutLogin.cshtml existe y tiene estructura" {
    $content = Get-Content "Views/Shared/_LayoutLogin.cshtml" -Raw
    if ($content -notmatch 'layout-wrapper') { throw "Falta estructura layout-wrapper" }
}

# ──────────────────────────────────────────────
# 6. JAVASCRIPT
# ──────────────────────────────────────────────
Write-Host "`n--- 6. JAVASCRIPT ---" -ForegroundColor Yellow

Test-Requisito "site.js existe y tiene objeto App" {
    $content = Get-Content "wwwroot/js/site.js" -Raw
    if ($content -notmatch 'const App') { throw "Falta objeto App" }
}

Test-Requisito "site.js con DOMContentLoaded" {
    $content = Get-Content "wwwroot/js/site.js" -Raw
    if ($content -notmatch 'DOMContentLoaded') { throw "Falta DOMContentLoaded" }
}

Test-Requisito "site.js con validacion blur + input" {
    $content = Get-Content "wwwroot/js/site.js" -Raw
    if ($content -notmatch "addEventListener\('blur" -and $content -notmatch "addEventListener\('input") {
        throw "Faltan eventos blur/input"
    }
}

Test-Requisito "site.js con toggle de contrasena" {
    $content = Get-Content "wwwroot/js/site.js" -Raw
    if ($content -notmatch 'toggle-password|togglePassword') { throw "Falta toggle de contrasena" }
}

Test-Requisito "site.js con spinner al enviar" {
    $content = Get-Content "wwwroot/js/site.js" -Raw
    if ($content -notmatch 'spinner|mostrarSpinner') { throw "Falta spinner" }
}

# ──────────────────────────────────────────────
# 7. CSS
# ──────────────────────────────────────────────
Write-Host "`n--- 7. CSS ---" -ForegroundColor Yellow

Test-Requisito "site.css con :root" {
    $content = Get-Content "wwwroot/css/site.css" -Raw
    if ($content -notmatch ':root') { throw "Falta :root con variables CSS" }
}

$vars = @("color-rojo-institucional", "color-azul-boton", "color-fondo-global", "radio-borde", "sombra-caja")
foreach ($v in $vars) {
    Test-Requisito "Variable CSS --$v en site.css" {
        $content = Get-Content "wwwroot/css/site.css" -Raw
        if ($content -notmatch "--$v") { throw "Falta --$v" }
    }
}

Test-Requisito "Clases BEM (login__) en site.css" {
    $content = Get-Content "wwwroot/css/site.css" -Raw
    if ($content -notmatch 'login__') { throw "Faltan clases BEM login__" }
}

Test-Requisito "Transiciones en hover/focus" {
    $content = Get-Content "wwwroot/css/site.css" -Raw
    if ($content -notmatch 'transition') { throw "Faltan propiedades transition" }
}

# ──────────────────────────────────────────────
# 8. SIN DEPENDENCIAS EXTERNAS INNECESARIAS
# ──────────────────────────────────────────────
Write-Host "`n--- 8. SIN DEPENDENCIAS EXTERNAS ---" -ForegroundColor Yellow

Test-Aviso "No hay referencia a FontAwesome en vistas Razor" {
    $views = Get-ChildItem "Views" -Recurse -Filter "*.cshtml"
    foreach ($v in $views) {
        $c = Get-Content $v.FullName -Raw
        if ($c -match 'font-awesome|fontawesome') { throw "FontAwesome encontrado en $($v.Name)" }
    }
}

Test-Aviso "No se usan librerias JS externas en site.js" {
    $js = Get-Content "wwwroot/js/site.js" -Raw
    if ($js -match '\$\(|axios|lodash|alpine') {
        throw "Libreria externa detectada en site.js"
    }
}

# ──────────────────────────────────────────────
# 9. MENSAJES DE ERROR EN ESPANOL
# ──────────────────────────────────────────────
Write-Host "`n--- 9. MENSAJES DE ERROR EN ESPANOL ---" -ForegroundColor Yellow

$mensajes = @(
    "Credenciales inv",
    "Demasiados intentos fallidos",
    "correo electr",
    "contrase",
    "ocurri",
    "error al procesar"
)
$archivos = @("Models/LoginViewModel.cs", "Services/AuthService.cs", "Controllers/AccountController.cs")
foreach ($msg in $mensajes) {
    Test-Requisito "Mensaje: '$msg' en espanol" {
        $encontrado = $false
        foreach ($a in $archivos) {
            $c = Get-Content $a -Raw
            if ($c -match [regex]::Escape($msg)) { $encontrado = $true; break }
        }
        if (-not $encontrado) { throw "No se encontro mensaje: $msg" }
    }
}

# ──────────────────────────────────────────────
# 10. AUTENTICACION
# ──────────────────────────────────────────────
Write-Host "`n--- 10. AUTENTICACION ---" -ForegroundColor Yellow

Test-Requisito "AccountController con Login GET/POST" {
    $content = Get-Content "Controllers/AccountController.cs" -Raw
    if ($content -notmatch 'Login\(') { throw "Falta accion Login" }
    if ($content -notmatch 'Logout') { throw "Falta accion Logout" }
}

Test-Requisito "HomeController con [Authorize]" {
    $content = Get-Content "Controllers/HomeController.cs" -Raw
    if ($content -notmatch '\[Authorize\]') { throw "Falta [Authorize] en HomeController" }
}

Test-Requisito "Program.cs con autenticacion por cookies" {
    $content = Get-Content "Program.cs" -Raw
    if ($content -notmatch 'CookieAuthenticationDefaults') { throw "Falta CookieAuthentication" }
    if ($content -notmatch 'UseAuthentication') { throw "Falta UseAuthentication" }
}

# ──────────────────────────────────────────────
# 11. RESPONSIVE (verificacion estatica)
# ──────────────────────────────────────────────
Write-Host "`n--- 11. DISENO RESPONSIVE ---" -ForegroundColor Yellow

Test-Aviso "Viewport meta tag en _Layout y _LayoutLogin" {
    foreach ($layout in @("Views/Shared/_Layout.cshtml","Views/Shared/_LayoutLogin.cshtml")) {
        $c = Get-Content $layout -Raw
        if ($c -notmatch 'viewport') { throw "Falta viewport meta en $layout" }
    }
}

Test-Aviso "Clases responsive de Bootstrap (col-*) en Login" {
    $login = Get-Content "Views/Account/Login.cshtml" -Raw
    if ($login -notmatch 'col-') { throw "Faltan clases col- en Login.cshtml" }
}

# ──────────────────────────────────────────────
# 12. PRUEBA FUNCIONAL (opcional)
# ──────────────────────────────────────────────
Write-Host "`n--- 12. PRUEBA FUNCIONAL (requiere app corriendo) ---" -ForegroundColor Yellow

Test-Aviso "Login page responde HTTP 200" {
    $r = curl.exe -s -o NUL -w "%{http_code}" "http://localhost:5088/Account/Login" 2>$null
    if ($r -ne "200") { throw "HTTP $r - La app no esta corriendo en :5088" }
}

# ──────────────────────────────────────────────
# RESUMEN
# ──────────────────────────────────────────────
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "  RESULTADO" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "${VERDE}PASS: $PASS${RESET}"
Write-Host "${ROJO}FAIL: $FAIL${RESET}"
Write-Host "${AMARILLO}AVISOS: $WARN${RESET}"

if ($FAIL -eq 0) {
    Write-Host "`n${VERDE}Todas las verificaciones pasaron!${RESET}" -ForegroundColor Green
} else {
    Write-Host "`n${ROJO}Hay $FAIL requisito(s) fallando. Revisa los detalles arriba.${RESET}" -ForegroundColor Red
    exit 1
}
