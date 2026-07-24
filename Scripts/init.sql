-- ============================================================
-- SCRIPT DE INICIALIZACIÓN — Base de datos
-- NOTA: El proyecto usa Entity Framework Core con migraciones
-- automáticas. Este script es solo como referencia para
-- despliegues manuales o cuando no se usa EF Core.
-- ============================================================

-- 1. Crear la base de datos (si no existe)
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'PruebaAhvaDB')
BEGIN
    CREATE DATABASE PruebaAhvaDB;
END
GO

USE PruebaAhvaDB;
GO

-- 2. Crear la tabla Usuarios (si no existe)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Usuarios]') AND type in (N'U'))
BEGIN
    CREATE TABLE Usuarios (
        Id              INT IDENTITY(1,1)   NOT NULL,
        Dni             NVARCHAR(8)         NOT NULL,
        Email           NVARCHAR(256)       NOT NULL,
        PasswordHash    NVARCHAR(512)       NOT NULL,
        Nombre          NVARCHAR(100)       NOT NULL,
        IntentosFallidos INT                NOT NULL DEFAULT 0,
        BloqueadoHasta  DATETIME2           NULL,
        FechaCreacion   DATETIME2           NOT NULL DEFAULT GETDATE(),
        CONSTRAINT PK_Usuarios PRIMARY KEY CLUSTERED (Id ASC),
        CONSTRAINT UQ_Usuarios_Dni UNIQUE (Dni),
        CONSTRAINT UQ_Usuarios_Email UNIQUE (Email)
    );
END
GO

-- 3. Insertar registros de prueba (solo como referencia)
--    NOTA: En producción, las contraseñas deben generarse con
--    el método AuthService.HashearPassword(). Los valores
--    aquí son solo para desarrollo local.
IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE Email = 'admin@demo.com')
BEGIN
    INSERT INTO Usuarios (Dni, Email, PasswordHash, Nombre)
    VALUES ('12345678', 'admin@demo.com', 'Admin123', 'Administrador');
END
GO

IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE Email = 'july@demo.com')
BEGIN
    INSERT INTO Usuarios (Dni, Email, PasswordHash, Nombre)
    VALUES ('87654321', 'july@demo.com', 'July123', 'July');
END
GO
