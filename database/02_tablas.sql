-- Tablas, restricciones e índices. Todas las fechas se guardan en UTC.
USE OsmiozEntradas;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
CREATE TABLE dbo.Usuarios
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
    NombreUsuario  NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Usuarios_NombreUsuario UNIQUE,
    NombreCompleto NVARCHAR(100)     NOT NULL,
    PasswordHash   NVARCHAR(200)     NOT NULL,
    Rol            VARCHAR(20)       NOT NULL CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Admin', 'Vendedor'))
);
GO

IF OBJECT_ID(N'dbo.Eventos', N'U') IS NULL
CREATE TABLE dbo.Eventos
(
    Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Eventos PRIMARY KEY,
    Nombre           NVARCHAR(150)     NOT NULL,
    FechaCelebracion DATETIME2(0)      NOT NULL,
    PrecioEntrada    DECIMAL(10,2)     NOT NULL CONSTRAINT CK_Eventos_Precio CHECK (PrecioEntrada >= 0),
    CapacidadTotal   INT               NOT NULL CONSTRAINT CK_Eventos_Capacidad CHECK (CapacidadTotal > 0),
    Activo           BIT               NOT NULL CONSTRAINT DF_Eventos_Activo DEFAULT (1),
    INDEX IX_Eventos_FechaCelebracion (FechaCelebracion)
);
GO

IF OBJECT_ID(N'dbo.Ventas', N'U') IS NULL
CREATE TABLE dbo.Ventas
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ventas PRIMARY KEY,
    EventoId       INT               NOT NULL CONSTRAINT FK_Ventas_Eventos REFERENCES dbo.Eventos (Id),
    VendedorId     INT               NOT NULL CONSTRAINT FK_Ventas_Vendedor REFERENCES dbo.Usuarios (Id),
    Cantidad       INT               NOT NULL CONSTRAINT CK_Ventas_Cantidad CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(10,2)     NOT NULL,
    ImporteTotal   DECIMAL(18,2)     NOT NULL,
    Fecha          DATETIME2(0)      NOT NULL CONSTRAINT DF_Ventas_Fecha DEFAULT (SYSUTCDATETIME()),
    Estado         VARCHAR(20)       NOT NULL CONSTRAINT DF_Ventas_Estado DEFAULT ('Confirmada'),
    FechaAnulacion DATETIME2(0)      NULL,
    AnuladaPorId   INT               NULL CONSTRAINT FK_Ventas_AnuladaPor REFERENCES dbo.Usuarios (Id),

    CONSTRAINT CK_Ventas_Importe CHECK (ImporteTotal = Cantidad * PrecioUnitario),
    -- Una venta confirmada no tiene datos de anulación y una anulada los tiene completos.
    CONSTRAINT CK_Ventas_Estado CHECK
    (
        (Estado = 'Confirmada' AND FechaAnulacion IS NULL AND AnuladaPorId IS NULL)
        OR (Estado = 'Anulada' AND FechaAnulacion IS NOT NULL AND AnuladaPorId IS NOT NULL)
    ),
    INDEX IX_Ventas_Evento_Estado (EventoId, Estado) INCLUDE (Cantidad),
    INDEX IX_Ventas_Vendedor_Fecha (VendedorId, Fecha DESC)
);
GO

-- Clave que envía el cliente para poder repetir una petición sin duplicar la venta.
-- Se agrega aparte para que el script también actualice una base creada antes de que existiera.
IF COL_LENGTH(N'dbo.Ventas', N'ClaveIdempotencia') IS NULL
    ALTER TABLE dbo.Ventas ADD ClaveIdempotencia UNIQUEIDENTIFIER NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Ventas_Vendedor_Clave' AND object_id = OBJECT_ID(N'dbo.Ventas'))
    CREATE UNIQUE INDEX UX_Ventas_Vendedor_Clave ON dbo.Ventas (VendedorId, ClaveIdempotencia)
    WHERE ClaveIdempotencia IS NOT NULL;
GO
