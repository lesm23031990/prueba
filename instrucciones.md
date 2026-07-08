# Instrucciones para el Agente de IA

## Stack tecnológico
- **Backend**: ASP.NET Core MVC (.NET 10) con C#
- **Frontend**: Bootstrap 5 + JavaScript vanilla
- **Base de datos**: SQL Server con Entity Framework Core
- **Autenticación**: ASP.NET Core Identity

## Prioridades del proyecto

### 1. Alta fidelidad visual
- Interfaces pixel-perfect basadas en diseños proporcionados
- Transiciones y animaciones CSS suaves
- Estados visuales para cada componente (hover, active, disabled, focus)
- Tipografía y espaciado consistentes
- Modo oscuro/claro si se solicita
- Loading skeletons o spinners mientras se cargan datos

### 2. Sistema de autenticación completo
- Registro de usuario con validación
- Inicio de sesión con "Recordarme"
- Recuperación de contraseña
- Roles (Admin, User) con autorización por controlador/vista
- Layout personalizado para usuarios logueados
- Mostrar nombre de usuario y foto/avatar en el navbar

### 3. Responsive design
- Mobile-first approach
- Menú hamburguesa en dispositivos móviles
- Tablas responsivas con scroll horizontal en mobile
- Formularios adaptables

## Convenciones del proyecto

### Naming
- Controladores: `[Nombre]Controller.cs`
- Vistas: `[Accion].cshtml` dentro de carpetas `[Controlador]/`
- Modelos: `[Nombre]ViewModel.cs` o `[Nombre].cs`
- Servicios: `I[Nombre]Service.cs` / `[Nombre]Service.cs`
- DbContext: `AppDbContext.cs`

### Vistas
- Layout principal: `Views/Shared/_Layout.cshtml`
- Layout para login: `Views/Shared/_LayoutLogin.cshtml` (si aplica)
- _ViewStart.cshtml define el Layout por defecto
- _ViewImports.cshtml con @using, @addTagHelper, etc.
- Partial views en `Views/Shared/` con prefijo `_`

### CSS
- Archivo principal: `wwwroot/css/site.css`
- Variables CSS en `:root`
- BEM naming: `.bloque__elemento--modificador`
- Breakpoints: sm: 576px, md: 768px, lg: 992px, xl: 1200px

### JavaScript
- Archivo principal: `wwwroot/js/site.js`
- Usar `DOMContentLoaded` para inicialización
- Fetch API para llamadas AJAX
- Validación de formularios: Bootstrap Validate + custom JS

## Flujo de trabajo
1. El agente presenta un plan (modo plan)
2. El usuario revisa y aprueba o solicita cambios
3. El agente ejecuta (modo build)
4. El agente verifica que el proyecto compile
5. El agente notifica al usuario
