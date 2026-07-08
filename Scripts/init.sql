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

-- 2. Crear la tabla Usuarios
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Usuarios]') AND type in (N'U'))
BEGIN
    CREATE TABLE Usuarios (
        Id          INT IDENTITY(1,1)   NOT NULL,
        Correo      NVARCHAR(256)       NOT NULL,
        Contrasena  NVARCHAR(512)       NOT NULL,
        Nombre      NVARCHAR(100)       NOT NULL,
        CONSTRAINT PK_Usuarios PRIMARY KEY CLUSTERED (Id ASC),
        CONSTRAINT UQ_Usuarios_Correo UNIQUE (Correo)
    );
END
GO

-- 3. Insertar registros de prueba
IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE Correo = 'admin@demo.com')
BEGIN
    INSERT INTO Usuarios (Correo, Contrasena, Nombre)
    VALUES ('admin@demo.com', 'Admin123', 'Administrador');
END
GO

IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE Correo = 'july@demo.com')
BEGIN
    INSERT INTO Usuarios (Correo, Contrasena, Nombre)
    VALUES ('july@demo.com', 'July123', 'July');
END
GO
