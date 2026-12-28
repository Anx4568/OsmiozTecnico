USE OsmiozEntradas;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/*
    Registra una venta controlando el cupo del evento.

    Resultado:
        0 = venta registrada
        1 = el evento no existe
        2 = el evento está inactivo
        3 = el evento ya se celebró
        4 = no quedan entradas suficientes
        5 = cantidad no válida

    @Disponibles devuelve el cupo que queda: tras la venta si salió bien, o el actual si no alcanzó.
*/
CREATE OR ALTER PROCEDURE dbo.usp_Venta_Registrar
    @EventoId    INT,
    @VendedorId  INT,
    @Cantidad    INT,
    @Resultado   INT OUTPUT,
    @VentaId     INT OUTPUT,
    @Disponibles INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON; -- cualquier error deshace la transacción completa

    SELECT @Resultado = 0, @VentaId = NULL, @Disponibles = NULL;

    IF @Cantidad IS NULL OR @Cantidad <= 0
    BEGIN
        SET @Resultado = 5;
        RETURN;
    END;

    DECLARE @Precio DECIMAL(10,2), @Capacidad INT, @Activo BIT, @Fecha DATETIME2(0);

    BEGIN TRANSACTION;

    -- UPDLOCK retiene la fila del evento hasta el COMMIT. Una segunda venta del mismo evento espera aquí
    -- y, cuando avanza, ya ve la primera: así dos ventas simultáneas no pueden gastar el mismo cupo.
    SELECT @Precio = PrecioEntrada, @Capacidad = CapacidadTotal, @Activo = Activo, @Fecha = FechaCelebracion
    FROM dbo.Eventos WITH (UPDLOCK, ROWLOCK)
    WHERE Id = @EventoId;

    IF @Capacidad IS NULL
        SET @Resultado = 1;
    ELSE IF @Activo = 0
        SET @Resultado = 2;
    ELSE IF @Fecha <= SYSUTCDATETIME()
        SET @Resultado = 3;
    ELSE
    BEGIN
        -- Las ventas anuladas no suman, por lo que sus entradas vuelven al cupo.
        SELECT @Disponibles = @Capacidad - ISNULL(SUM(Cantidad), 0)
        FROM dbo.Ventas
        WHERE EventoId = @EventoId AND Estado = 'Confirmada';

        IF @Cantidad > @Disponibles
            SET @Resultado = 4;
        ELSE
        BEGIN
            INSERT INTO dbo.Ventas (EventoId, VendedorId, Cantidad, PrecioUnitario, ImporteTotal)
            VALUES (@EventoId, @VendedorId, @Cantidad, @Precio, @Cantidad * @Precio);

            SET @VentaId = CONVERT(INT, SCOPE_IDENTITY());
            SET @Disponibles = @Disponibles - @Cantidad;
        END;
    END;

    COMMIT TRANSACTION;
END;
GO
