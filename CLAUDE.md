# Osmioz Entradas

Reto técnico .NET: venta de entradas para eventos con cupo limitado y varios vendedores a la vez.
API (ASP.NET Core Web API + SQL Server) e interfaz Razor Pages que la consume por HTTP.

Empieza por [docs/INDICE.md](docs/INDICE.md) y abre solo la nota que necesites.

## Comandos

```powershell
./database/instalar.ps1                          # crea OsmiozEntradas en LocalDB (-Recrear la borra antes)
dotnet run --project src/Osmioz.Entradas.Api     # http://localhost:5080/swagger
dotnet run --project src/Osmioz.Entradas.Web     # http://localhost:5081
dotnet test
```

## Reglas

- El registro de ventas pasa siempre por `dbo.usp_Venta_Registrar`; nada de SQL dinámico.
- El total y el vendedor los decide el servidor. Los DTO de entrada no tienen esos campos.
- Nunca se guarda un contador de disponibles: se calcula con las ventas confirmadas.
- Las ventas no se borran; se anulan una sola vez.
- E/S siempre asíncrona: sin `.Result` ni `.Wait()`.
- Fechas en UTC en BD y API; la Web convierte a la zona configurada.
- Sin secretos en el repositorio: la clave JWT va en user-secrets.
- Los scripts de `database/` son la fuente del esquema; si cambian, ajusta el `DbContext`.
