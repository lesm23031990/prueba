---
id: SPEC-001
title: Recuperación de contraseña (ForgotPassword)
status: draft
layers: [backend, frontend, js, db]
depends_on: []
---

## Stack

- Backend: ASP.NET Core MVC, C# con nullable
- Frontend: Bootstrap 5, JavaScript ES6+
- DB: SQL Server via EF Core
- Email: SMTP con redirect configurable en desarrollo

## Contexto

El usuario olvida su contraseña y necesita recuperar el acceso.
El sistema debe permitirle solicitar un token de verificación por email,
y luego usarlo para establecer una nueva contraseña.

## Comportamiento (Gherkin)

```gherkin
Feature: Recuperación de contraseña

  Scenario: Solicitud de recuperación exitosa
    Given el usuario está en /Account/ForgotPassword
    When ingresa "admin@demo.com"
    And confirma su DNI "12345678"
    Then recibe un email con un enlace de recuperación
    And el token de recuperación expira en 24 horas
    And ve el mensaje "Si el correo existe, recibirás instrucciones"

  Scenario: Token válido
    Given el usuario hace clic en el enlace del email
    When el token es válido y no ha expirado
    Then ve el formulario para establecer nueva contraseña
    And debe ingresar: nueva contraseña + confirmación

  Scenario: Token expirado
    Given el usuario hace clic en el enlace del email
    When el token ha expirado (>24h)
    Then ve un mensaje "El enlace ha expirado. Solicita uno nuevo."
    And hay un enlace para volver a /Account/ForgotPassword

  Scenario: Token reutilizado
    Given el usuario ya restableció su contraseña con el token X
    When intenta usar el mismo token X nuevamente
    Then ve el mensaje "El enlace de recuperación no es válido o ya fue usado"
    And NO se cambia la contraseña
    And el token permanece marcado como usado

  Scenario: Restablecimiento exitoso
    Given el usuario tiene un token válido
    When ingresa "NuevaPass123" y confirma "NuevaPass123"
    Then su contraseña se actualiza
    And el token se marca como usado
    And es redirigido al login con mensaje "Contraseña actualizada"
```

## Diagrama de flujo

```mermaid
sequenceDiagram
    actor U as Usuario
    participant F as /ForgotPassword
    participant S as Servicio
    participant DB as BD
    participant E as EmailService

    U->>F: POST email + dni
    F->>S: SolicitarResetAsync(email, dni)
    S->>DB: Buscar usuario por email y dni
    alt Usuario encontrado
        S->>DB: Crear token (GUID, expira 24h)
        S->>E: Enviar email con enlace + token
        E-->>U: Email con reset link
        F-->>U: "Si el correo existe, recibirás instrucciones"
    else Usuario no encontrado
        F-->>U: Mismo mensaje (seguridad)
    end
```

## Reglas de validación

### Lado cliente (JavaScript)

- Email: formato válido, no vacío
- DNI: 8 dígitos numéricos
- Nueva contraseña: min 8 caracteres, 1 mayúscula, 1 número
- Confirmación: debe coincidir con nueva contraseña

### Lado servidor (C# Data Annotations)

- `ForgotPasswordRequest`: `[Required]` Email, `[Required]` Dni `[StringLength(8)]`
- `ResetPasswordRequest`: `[Required]` Token, `[Required]` NewPassword con regex, `[Compare]` ConfirmPassword

## Contrato de datos

### Nuevo modelo: PasswordResetToken

| Columna | Tipo | Restricción |
|---------|------|-------------|
| Id | int | PK autoincremental |
| UsuarioId | int | FK → Usuarios.Id |
| Token | string(512) | UNIQUE, NOT NULL |
| FechaExpiracion | datetime2 | NOT NULL |
| Usado | bool | DEFAULT false |
| FechaCreacion | datetime2 | DEFAULT GETDATE() |

### ViewModels

```yaml
ForgotPasswordRequest:
  Email: string, email format, required
  Dni: string, length 8, required

ResetPasswordRequest:
  Token: string, required
  NewPassword: string, min 8, regex "1 mayuscula + 1 numero", required
  ConfirmPassword: string, compare with NewPassword, required
```

## UI / UX

- **/Account/ForgotPassword**: formulario simple (email + dni), centrado, mismo layout login
- **/Account/ResetPassword**: formulario (nueva pass + confirmar), centrado
- **Email**: HTML template con logo institucional, enlace clickeable, aviso de expiración

## Mensajes de error

| Situación | Mensaje |
|-----------|---------|
| Email vacío | "El correo electrónico es obligatorio." |
| DNI vacío | "El DNI es obligatorio." |
| DNI inválido | "El DNI debe tener 8 dígitos." |
| Password débil | "La contraseña debe tener al menos 8 caracteres, una mayúscula y un número." |
| Confirmación no coincide | "Las contraseñas no coinciden." |
| Token inválido | "El enlace de recuperación no es válido o ya fue usado." |
| Token expirado | "El enlace ha expirado. Solicita uno nuevo." |
| Éxito al enviar | "Si el correo existe, recibirás instrucciones para restablecer tu contraseña." |
| Éxito al resetear | "Contraseña actualizada correctamente. Inicia sesión con tu nueva contraseña." |
| Error interno | "Ocurrió un error al procesar la solicitud. Intenta de nuevo." |

## Configuración de email (ya existe en appsettings.json)

```json
"EmailSettings": {
  "Enabled": false,
  "DevRedirectEmail": "tu@email.com"
}
```

En desarrollo, **todos** los correos se redirigen a `DevRedirectEmail` sin tocar código.

## Comportamiento del token

1. Al solicitar recuperación, se genera un GUID único como token
2. El token expira en 24 horas
3. Al usar el token para cambiar la contraseña, `Usado = true`
4. Si se intenta usar un token con `Usado = true`, se rechaza automáticamente
5. Si se intenta usar un token expirado, se rechaza con mensaje específico

## Criterios de verificación

- [ ] `dotnet build` sin errores
- [ ] Migración agrega tabla PasswordResetTokens
- [ ] GET /Account/ForgotPassword → 200
- [ ] POST /Account/ForgotPassword con email existente → mismo mensaje (seguridad informacional)
- [ ] Token se crea en BD con expiración 24h
- [ ] Email se envía (o se loggea si SMTP deshabilitado)
- [ ] GET /Account/ResetPassword?token=xxx → 200 si válido
- [ ] GET /Account/ResetPassword?token=xxx → redirect si expirado
- [ ] GET /Account/ResetPassword?token=xxx → redirect si ya usado
- [ ] POST /Account/ResetPassword → cambia password y redirige al login
- [ ] Token marcado como usado después del reset
- [ ] Reutilizar el mismo token → mensaje de error
- [ ] `.\verificar.ps1` sin FAILs
