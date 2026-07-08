-- ============================================================
-- SCRIPT DE INICIALIZACIÓN — PruebaAhvaDB
-- ============================================================

-- 1. Crear la base de datos
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'PruebaAhvaDB')
BEGIN
    CREATE DATABASE PruebaAhvaDB;
END
GO

USE PruebaAhvaDB;
GO

-- 1.1 Agregar columna Dni a tablas existentes (sin eliminar nada)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Usuarios]') AND type in (N'U'))
   AND NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Usuarios]') AND name = 'Dni')
BEGIN
    ALTER TABLE Usuarios ADD Dni NVARCHAR(8) NOT NULL CONSTRAINT DF_Usuarios_Dni DEFAULT '';
    ALTER TABLE Usuarios ADD CONSTRAINT UQ_Usuarios_Dni UNIQUE (Dni);
END
GO

-- 2. Crear la tabla Usuarios (si no existe)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Usuarios]') AND type in (N'U'))
BEGIN
    CREATE TABLE Usuarios (
        Id          INT IDENTITY(1,1)   NOT NULL,
        Dni         NVARCHAR(8)         NOT NULL,
        Correo      NVARCHAR(256)       NOT NULL,
        Contrasena  NVARCHAR(512)       NOT NULL,
        Nombre      NVARCHAR(100)       NOT NULL,
        CONSTRAINT PK_Usuarios PRIMARY KEY CLUSTERED (Id ASC),
        CONSTRAINT UQ_Usuarios_Dni UNIQUE (Dni),
        CONSTRAINT UQ_Usuarios_Correo UNIQUE (Correo)
    );
END
GO

-- 3. Insertar registros de prueba
IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE Correo = 'admin@demo.com')
BEGIN
    INSERT INTO Usuarios (Dni, Correo, Contrasena, Nombre)
    VALUES ('12345678', 'admin@demo.com', 'Admin123', 'Administrador');
END
GO

IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE Correo = 'july@demo.com')
BEGIN
    INSERT INTO Usuarios (Dni, Correo, Contrasena, Nombre)
    VALUES ('87654321', 'july@demo.com', 'July123', 'July');
END
GO
