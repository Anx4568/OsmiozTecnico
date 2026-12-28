-- Datos de prueba. Las fechas son relativas al día de instalación para que el escenario no caduque.
-- Las contraseñas están documentadas en el README; aquí solo se guarda su hash (PBKDF2, formato de ASP.NET Identity).
USE OsmiozEntradas;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios)
INSERT INTO dbo.Usuarios (NombreUsuario, NombreCompleto, PasswordHash, Rol)
VALUES
    (N'admin',     N'Ana Administradora', N'AQAAAAIAAYagAAAAEFSFk31k6LUHVqjhJDYdUG85P0LlBEP7HWcDb7GV+8w9V6a4egz96obT9o4DiJuLAw==', 'Admin'),
    (N'vendedor',  N'Víctor Vendedor',    N'AQAAAAIAAYagAAAAENiMlBle4qZFnrR+8TvPDEg25QDnEF1hggfgCOHfyd9Kk6PuyU68GdYbKqVdElKQNA==', 'Vendedor'),
    (N'vendedor2', N'Valeria Vendedora',  N'AQAAAAIAAYagAAAAEJlIcuoGoQYlknL6rnx21Dup+I3dujq2P1D14CU7BgiSImtvY2zB6Kj6h5EtJhdxpw==', 'Vendedor');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Eventos)
BEGIN
    DECLARE @Hoy DATETIME2(0) = CONVERT(DATE, SYSUTCDATETIME());

    INSERT INTO dbo.Eventos (Nombre, FechaCelebracion, PrecioEntrada, CapacidadTotal, Activo)
    VALUES
        (N'Concierto íntimo (cupo de 5)', DATEADD(DAY, 30, @Hoy),  50.00,     5, 1),
        (N'Feria gastronómica (inactivo)', DATEADD(DAY, 45, @Hoy), 25.00,   500, 0),
        (N'Festival de verano (ya pasó)', DATEADD(DAY, -10, @Hoy), 80.00,  1000, 1),
        (N'Gran concierto en el estadio', DATEADD(DAY, 90, @Hoy), 120.50, 45000, 1);
END;
GO
