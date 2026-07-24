# Instrucciones para el Agente de IA (OpenCode)

## Stack del proyecto

| Capa         | Tecnología                                                   |
|--------------|--------------------------------------------------------------|
| Backend      | ASP.NET Core MVC (.NET 10), C# con nullable habilitado       |
| Frontend     | HTML5, CSS3, Bootstrap 5 (clases nativas), JavaScript ES6+   |
| Base de datos| SQL Server LocalDB / Express, ADO.NET o Entity Framework Core |
| Autenticación| Cookies + Session (ASP.NET Core Identity es opcional)        |

## Objetivo principal

Replicar de forma **exacta** un flujo de inicio de sesión basado en un diseño de Figma. Esto implica:

- Fidelidad visual absoluta: colores, tipografía, espaciados, bordes, sombras, radios, posiciones.
- Validaciones estrictas tanto en cliente (JavaScript) como en servidor (C#).
- Control de errores con mensajes descriptivos en español.
- Demostración funcional 100% local (localhost) sin dependencias externas.

## Directrices de desarrollo

### 1. Código limpio y autodescriptivo

- Variables y métodos con nombres que expliquen su propósito.
- Evitar comentarios obvios; comentar solo lógica de negocio compleja o decisiones de diseño.
- Comentarios **siempre en español**.
- Una responsabilidad por método/clase (principio SRP).

### 2. Sin dependencias externas innecesarias

- No instalar paquetes NuGet, librerías CSS/JS o iconos que no sean estrictamente necesarios.
- Bootstrap 5 ya incluido como librería manejada por LibMan o CDN local.
- JavaScript nativo sin jQuery, Lodash, Alpine.js, etc.
- Iconos: usar SVG inline o emojis Unicode. No FontAwesome, Bootstrap Icons, etc.

### 3. Organización del código

**Backend (C#):**
- Controladores en `Controllers/` con sufijo `Controller.cs`.
- ViewModels en `Models/` con Data Annotations y mensajes en español.
- Lógica de negocio en `Services/` (interfaz + implementación).
- Acceso a datos en `Data/` (DbContext o repositorios ADO.NET).

**Frontend (Vistas):**
- Cada vista Razor usa `@model` fuertemente tipado.
- Tag Helpers de ASP.NET Core para formularios y enlaces.
- Layout de login (`_LayoutLogin.cshtml`) sin navbar ni footer, centrado.
- Layout general (`_Layout.cshtml`) con navbar y footer para rutas autenticadas.

**JavaScript:**
- Un solo archivo `wwwroot/js/site.js`.
- Todo dentro de `DOMContentLoaded`.
- Funciones agrupadas en un objeto `App` o IIFE.
- Validación en tiempo real (blur + input), toggle de contraseña, spinner al enviar.

**CSS:**
- Archivo `wwwroot/css/site.css`.
- Variables CSS en `:root` con la paleta exacta del diseño Figma.
- BEM para clases personalizadas.
- Transition en hover/focus de todos los elementos interactivos.

### 4. Flujo de autenticación

1. Usuario ingresa email y contraseña.
2. Validación en cliente: formato de email, longitud y complejidad de contraseña.
3. Envío del formulario vía POST con anti-forgery token.
4. Validación en servidor con Data Annotations.
5. Verificación contra base de datos (SQL Server).
6. Si credenciales válidas: crear cookie de autenticación y redirigir a Dashboard.
7. Si credenciales inválidas: mostrar mensaje de error sin recargar (si es AJAX) o con recarga (POST tradicional).
8. Bloqueo temporal tras N intentos fallidos (opcional pero recomendado).

### 5. Control de errores

| Situación                          | Mensaje para el usuario                                          |
|------------------------------------|------------------------------------------------------------------|
| Email vacío o inválido             | "El correo electrónico es obligatorio y debe tener un formato válido." |
| Contraseña vacía o muy corta       | "La contraseña debe tener al menos 8 caracteres, una mayúscula y un número." |
| Credenciales incorrectas           | "Credenciales inválidas. Verifica tus datos e intenta de nuevo." |
| Cuenta bloqueada                   | "Demasiados intentos fallidos. Intenta de nuevo en 15 minutos."  |
| Error interno del servidor         | "Ocurrió un error al procesar la solicitud. Intenta de nuevo."   |
| Sesión expirada                    | "Tu sesión ha expirado. Inicia sesión nuevamente."               |
| Sin conexión al servidor           | "Error de conexión. Verifica tu red e intenta de nuevo."         |

### 6. Base de datos SQL Server

**Modelo de datos mínimo (tabla Usuarios):**

| Columna          | Tipo         | Restricción        |
|------------------|--------------|--------------------|
| Id               | int          | PK, autoincremental|
| Email            | nvarchar(256)| UNIQUE, NOT NULL   |
| PasswordHash     | nvarchar(512)| NOT NULL           |
| Nombre           | nvarchar(100)| NOT NULL           |
| IntentosFallidos | int          | DEFAULT 0          |
| BloqueadoHasta   | datetime2    | NULL               |
| FechaCreacion    | datetime2    | DEFAULT GETDATE()  |

**Conexión (appsettings.json):**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=LoginDemo;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

**Seed de desarrollo:**
```csharp
// Usuario de prueba para demostración
new Usuario {
    Email = "admin@demo.com",
    PasswordHash = BCrypt.HashPassword("Admin123"),
    Nombre = "Administrador",
    FechaCreacion = DateTime.UtcNow
};
```

### 7. Verificación y entrega

Antes de dar por terminada una tarea, el agente debe:

1. Ejecutar `dotnet build` y verificar que no haya errores de compilación.
2. Confirmar que todas las rutas de la navegación funcionan (login -> dashboard).
3. Revisar que los mensajes de error se muestren correctamente.
4. Asegurar que el diseño se vea correctamente en al menos 2 resoluciones (375px y 1280px).
5. Notificar al usuario que el entorno está listo con un resumen de lo implementado.

---

*Documento generado para guiar al agente OpenCode en el desarrollo del flujo de login con ASP.NET Core MVC, Bootstrap 5, JavaScript ES6+ y SQL Server.*
