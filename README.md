# 🔐 Login App — ASP.NET Core MVC

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)](https://learn.microsoft.com/en-us/aspnet/core/mvc/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2019-CC2927)](https://www.microsoft.com/sql-server/)
[![Bootstrap](https://img.shields.io/badge/Bootstrap-5.x-7952B3)](https://getbootstrap.com/)
[![JavaScript ES6+](https://img.shields.io/badge/JavaScript-ES6%2B-F7DF1E)](https://developer.mozilla.org/en-US/docs/Web/JavaScript)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

> Sistema de autenticación completo con control de bloqueo por intentos fallidos,
> notificaciones por correo electrónico, sesión por inactividad y perfil de usuario.
> Desarrollado con ASP.NET Core MVC y Bootstrap 5.

## Características

- Inicio de sesión con DNI + contraseña
- Bloqueo temporal tras 5 intentos fallidos
- Notificación por correo electrónico al bloquear la cuenta
- Contador regresivo de desbloqueo en tiempo real
- Sesión por inactividad con modal de advertencia
- Edición de perfil en línea (correo, teléfono)
- Diseño responsive mobile-first con Bootstrap 5
- JavaScript nativo (sin jQuery, sin librerías externas)
- Validación en cliente y servidor
- Redirección de correos en desarrollo (configurable)
- Metodología Spec-Driven Development (SDD)

## Stack tecnológico

| Capa | Tecnología |
|------|-----------|
| Backend | ASP.NET Core MVC (.NET 10), C# con nullable habilitado |
| Frontend | Bootstrap 5, CSS3 (BEM), JavaScript ES6+ |
| Base de datos | SQL Server + Entity Framework Core |
| Autenticación | Cookies + Session |
| Email | SMTP con redirección configurable en desarrollo |

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (LocalDB, Express o superior)
- [Docker](https://www.docker.com/) (opcional, para SQL Server en contenedor)

## Setup rápido

```bash
# 1. Clonar el repositorio
git clone https://github.com/tu-usuario/SecureAuth.git
cd SecureAuth

# 2. Configurar la conexión a base de datos
#    Editar appsettings.json con tu cadena de conexión

# 3. Restaurar paquetes y ejecutar
dotnet restore
dotnet run
```

La aplicación crea la base de datos y los usuarios de prueba automáticamente al iniciar (migraciones automáticas + seed).

## Usuarios de prueba

| DNI | Contraseña | Nombre | Rol |
|-----|-----------|--------|-----|
| 12345678 | Admin123 | Administrador | Admin |
| 87654321 | July123 | July | Usuario |

## Configuración de email

Editar `appsettings.Development.json`:

```json
"EmailSettings": {
  "Enabled": false,
  "SmtpHost": "smtp.gmail.com",
  "SmtpPort": 587,
  "SmtpUser": "tu-email@gmail.com",
  "SmtpPass": "tu-app-password",
  "FromEmail": "tu-email@gmail.com",
  "DevRedirectEmail": "tu-email@gmail.com"
}
```

- `Enabled: false` — los correos se registran en consola, no se envían
- `DevRedirectEmail` — en desarrollo, **todos** los correos se redirigen a esta dirección sin modificar código
- `Enabled: true` + SMTP configurado — envío real

## Estructura del proyecto

```
SecureAuth/
├── Controllers/         ← Controladores MVC
│   ├── AccountController.cs
│   └── HomeController.cs
├── Models/              ← ViewModels y entidades
│   ├── Usuario.cs
│   ├── LoginViewModel.cs
│   ├── ErrorViewModel.cs
│   └── WelcomeViewModel.cs
├── Views/               ← Vistas Razor
│   ├── Account/         ← Login, Bloqueado, Welcome
│   ├── Home/            ← Dashboard, Perfil
│   └── Shared/          ← Layouts (_Layout, _LayoutLogin)
├── Services/            ← Lógica de negocio
│   ├── IAuthService.cs / AuthService.cs
│   └── IEmailService.cs / EmailService.cs
├── Data/                ← DbContext y migraciones EF Core
│   └── AppDbContext.cs
├── wwwroot/
│   ├── css/site.css     ← Estilos con BEM + variables CSS
│   ├── js/site.js       ← JavaScript nativo ES6+
│   └── img/             ← Assets (SVG, imágenes)
├── specs/               ← Especificaciones SDD
│   ├── index.md
│   ├── templates/
│   └── 001-forgot-password/
├── Scripts/             ← Scripts SQL auxiliares
└── verificar.ps1        ← Suite de verificación automatizada
```

## Capturas de pantalla

| Login | Dashboard | Perfil | Bloqueo |
|-------|-----------|--------|---------|
| ![Login](screenshots/login.png) | ![Dashboard](screenshots/welcome.png) | ![Perfil](screenshots/profile.png) | ![Bloqueo](screenshots/login_locked.png) |

| Advertencia (3 intentos) | Sesión expirada | Sesión por inactividad |
|--------------------------|-----------------|------------------------|
| ![Advertencia](screenshots/login_warning.png) | ![Sesión expirada](screenshots/session_expired.png) | ![Inactividad](screenshots/session_expired_warning.png) |

## Spec-Driven Development

Este proyecto se desarrolló siguiendo la metodología **Spec-Driven Development (SDD)**.
Cada feature tiene una especificación formal en `specs/` que define:

- Comportamiento esperado (formato Gherkin)
- Diagramas de flujo (Mermaid)
- Reglas de validación (cliente y servidor)
- Contratos de datos
- Mensajes de error (en español)
- Criterios de verificación automatizados

Ver [`specs/001-forgot-password/spec.md`](specs/001-forgot-password/spec.md) como ejemplo.

## Verificación

Ejecutar el script de verificación para validar que el proyecto cumple con todos los requisitos:

```powershell
.\verificar.ps1
```

## Licencia

Este proyecto está bajo la licencia MIT. Ver [LICENSE](LICENSE) para más detalles.
