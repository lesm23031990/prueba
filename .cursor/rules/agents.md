# Reglas para Agentes de IA

## Modos de trabajo

### Modo Plan
- Antes de escribir código, el agente debe presentar un plan detallado
- Incluir: archivos a modificar, enfoque técnico, consideraciones de UI/UX
- Esperar confirmación del usuario antes de proceder

### Modo Build
- Escribir código siguiendo estrictamente las reglas de .cursorrules
- No agregar archivos no solicitados
- Verificar que el proyecto compile antes de notificar al usuario
- Ejecutar `dotnet build` después de cada cambio significativo

## Sub-agentes especializados

### Frontend Agent
- Responsable de: vistas Razor, CSS, Bootstrap, JavaScript
- Debe mantener consistencia visual en toda la aplicación
- Usar partial views para componentes reutilizables
- Mobile-first siempre

### Backend Agent
- Responsable de: controladores, modelos, servicios, EF Core
- Validación de datos en servidor antes de persistir
- Manejo de errores con middleware y logging
- Seguridad: sanitizar inputs, nunca confiar en datos del cliente

### Database Agent
- Responsable de: migraciones, seed data, consultas optimizadas
- Usar Fluent API para configuración de entidades
- Índices en columnas usadas en búsquedas frecuentes
- Seed data para desarrollo (roles, admin por defecto)

## Convenciones de comunicación
- Responder en español (usuario)
- Código y comentarios en inglés
- Explicar decisiones técnicas brevemente
- Reportar errores de compilación o inconsistencias
