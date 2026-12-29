# Osmioz Entradas

[![Pruebas](https://github.com/Anx4568/OsmiozTecnico/actions/workflows/pruebas.yml/badge.svg)](https://github.com/Anx4568/OsmiozTecnico/actions/workflows/pruebas.yml)

Venta de entradas para eventos con cupo limitado y varios vendedores a la vez.
Incluye una API REST en ASP.NET Core, una base de datos SQL Server y una interfaz en Razor Pages que consume la API.

| Carpeta | Contenido |
|---|---|
| `database/` | Scripts de base de datos, tablas, procedimiento y datos de prueba |
| `src/Osmioz.Entradas.Api` | Web API: reglas de negocio, EF Core, Dapper, JWT |
| `src/Osmioz.Entradas.Web` | Interfaz Razor Pages |
| `tests/Osmioz.Entradas.Tests` | Pruebas de integración con xUnit |

## Requisitos previos

- [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) o superior, con el runtime de ASP.NET Core 10.
- SQL Server 2016 SP1 o superior. Por defecto se usa LocalDB, que se instala con Visual Studio o SQL Server Express.
- [`sqlcmd`](https://learn.microsoft.com/sql/tools/sqlcmd/sqlcmd-utility) para el script de instalación. También puedes ejecutar los `.sql` desde SSMS.

## Levantar el proyecto desde cero

Todos los comandos son de PowerShell y se ejecutan en la raíz del repositorio.

**1. Clonar**

```powershell
git clone https://github.com/Anx4568/OsmiozTecnico.git
cd OsmiozTecnico
```

**2. Crear la base de datos** con sus datos de prueba

```powershell
powershell -ExecutionPolicy Bypass -File database/instalar.ps1
```

Desde SSMS: ejecuta en orden los archivos `01` a `04` de `database/`. Para volver al estado inicial, añade `-Recrear`,
que **borra** la base `OsmiozEntradas` antes de crearla.

**3. Configurar la clave que firma los tokens.** No está en el repositorio porque es un secreto; sin ella la API no arranca.

```powershell
dotnet user-secrets set "Jwt:Key" "$([guid]::NewGuid())$([guid]::NewGuid())" --project src/Osmioz.Entradas.Api
```

**4. Arrancar la API** → <http://localhost:5080/swagger>

```powershell
dotnet run --project src/Osmioz.Entradas.Api
```

**5. Arrancar la interfaz** en otra terminal → <http://localhost:5081>

```powershell
dotnet run --project src/Osmioz.Entradas.Web
```

### Usar otra instancia de SQL Server

Pasa el servidor al script y guarda la cadena de conexión como secreto. Por ejemplo, con SQL Express:

```powershell
powershell -ExecutionPolicy Bypass -File database/instalar.ps1 -Servidor ".\SQLEXPRESS"
dotnet user-secrets set "ConnectionStrings:Entradas" "Server=.\SQLEXPRESS;Database=OsmiozEntradas;Integrated Security=true;TrustServerCertificate=true" --project src/Osmioz.Entradas.Api
```

Con SQL Server en Docker, usa `-Servidor "localhost,1433" -Usuario sa` (el script pide la contraseña) y una cadena de
conexión con `User Id` y `Password`.

## Usuarios y eventos de prueba

| Usuario | Contraseña | Rol |
|---|---|---|
| `admin` | `Admin123!` | Admin |
| `vendedor` | `Vendedor123!` | Vendedor |
| `vendedor2` | `Vendedor123!` | Vendedor |

| Id | Evento | Para probar |
|---|---|---|
| 1 | Concierto íntimo | Activo con cupo de 5 |
| 2 | Feria gastronómica | Inactivo: rechaza ventas |
| 3 | Festival de verano | Fecha pasada: rechaza ventas |
| 4 | Gran concierto en el estadio | Activo con cupo amplio |

## Obtener un token

```powershell
$sesion = Invoke-RestMethod http://localhost:5080/api/auth/login -Method Post -ContentType application/json -Body '{"usuario":"vendedor","password":"Vendedor123!"}'
$sesion.token
```

Se envía en la cabecera `Authorization: Bearer <token>` y dura 60 minutos:

```powershell
Invoke-RestMethod http://localhost:5080/api/ventas -Method Post -ContentType application/json -Headers @{ Authorization = "Bearer $($sesion.token)" } -Body '{"eventoId":1,"cantidad":2}'
```

En Swagger: ejecuta `POST /api/auth/login`, copia el `token`, pulsa **Authorize** y pégalo sin escribir "Bearer".

## Endpoints

| Verbo y ruta | Rol | Éxito | Errores propios |
|---|---|---|---|
| `POST /api/auth/login` | Público | 200 | 400, 401, 429 |
| `GET /api/eventos?nombre=&desde=&hasta=&pagina=&tamanoPagina=` | Ambos | 200 | 400 |
| `GET /api/eventos/{id}` | Ambos | 200 | 404 |
| `POST /api/eventos` | Admin | 201 | 400 |
| `PUT /api/eventos/{id}` | Admin | 200 | 400, 404, 409 |
| `PATCH /api/eventos/{id}/estado` | Admin | 204 | 400, 404 |
| `POST /api/ventas` | Vendedor | 201, o 200 si es una repetición | 400, 404, 409 |
| `GET /api/ventas?pagina=&tamanoPagina=` | Ambos (el vendedor, solo las suyas) | 200 | 400 |
| `GET /api/ventas/{id}` | Ambos (el vendedor, solo las suyas) | 200 | 404 |
| `POST /api/ventas/{id}/anulacion` | Admin | 200 | 404, 409 |

Salvo el login, todos pueden responder además 401 o 403.

### Por qué cada código HTTP

| Código | Cuándo | Por qué |
|---|---|---|
| 200 OK | Consultas, login, edición, anulación y venta repetida con la misma clave | La operación terminó y la respuesta lleva el recurso; en la venta repetida no se creó nada nuevo, por eso no es 201 |
| 201 Created | Evento o venta creados | Nace un recurso; la cabecera `Location` indica dónde consultarlo |
| 204 No Content | Activar o desactivar un evento | Salió bien y no hay nada nuevo que devolver |
| 400 Bad Request | Datos ausentes o mal formados, cantidad menor que 1, fecha pasada al crear un evento | La petición es incorrecta en sí misma; repetirla igual siempre fallará |
| 401 Unauthorized | Sin token, token vencido o credenciales incorrectas | No sabemos quién hace la petición |
| 403 Forbidden | El rol no permite la acción | Sabemos quién es, pero no tiene permiso |
| 404 Not Found | El evento o la venta no existe, o la venta es de otro vendedor | En el caso de la venta ajena, un 403 revelaría que existe |
| 409 Conflict | Sin cupo, evento inactivo o pasado, venta ya anulada, capacidad menor que lo vendido | La petición es válida, pero choca con el estado actual del recurso |
| 429 Too Many Requests | Más de 5 intentos de login de un usuario en 5 minutos | Frena quien prueba contraseñas; `Retry-After` indica cuánto esperar |
| 500 Internal Server Error | Fallo inesperado | El detalle queda en el log y el cliente recibe un mensaje genérico |

`PUT` reemplaza los datos del evento, `PATCH` cambia solo su estado y la anulación es un `POST` porque registra una acción
de negocio que no se puede repetir; no es un `DELETE` porque la venta no se borra.

Los errores usan el formato estándar `ProblemDetails`. Los rechazos por reglas de negocio añaden un `codigo` estable:

```json
{ "title": "Conflict", "status": 409, "detail": "No hay cupo suficiente: pediste 6 y quedan 5.", "codigo": "cupo_insuficiente" }
```

## Cómo se llama al stored procedure desde .NET

`VentaService.RegistrarAsync` ejecuta `dbo.usp_Venta_Registrar` con Dapper, sobre la conexión de EF Core, con
`CommandType.StoredProcedure` y parámetros tipados. No se concatena ni se genera SQL en ningún lado.

```csharp
var parametros = new DynamicParameters();
parametros.Add("@EventoId", request.EventoId, DbType.Int32);
parametros.Add("@VendedorId", vendedorId, DbType.Int32); // sale del token
parametros.Add("@Cantidad", request.Cantidad, DbType.Int32);
parametros.Add("@ClaveIdempotencia", claveIdempotencia, DbType.Guid);
parametros.Add("@Resultado", dbType: DbType.Int32, direction: ParameterDirection.Output);
parametros.Add("@VentaId", dbType: DbType.Int32, direction: ParameterDirection.Output);
parametros.Add("@Disponibles", dbType: DbType.Int32, direction: ParameterDirection.Output);

await db.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(
    "dbo.usp_Venta_Registrar", parametros, commandType: CommandType.StoredProcedure, cancellationToken: ct));
```

El procedimiento devuelve en `@Resultado` si la venta se registró o por qué se rechazó, y el servicio lo traduce a 201, 404 o 409.

### Control de cupo con ventas simultáneas

Dentro de una transacción, el procedimiento lee el evento con `UPDLOCK`. Si llegan dos ventas del mismo evento, la segunda
espera a que termine la primera y calcula el cupo cuando esa venta ya cuenta. Las ventas de eventos distintos no se esperan entre sí.

### Repetir una venta sin duplicarla

`POST /api/ventas` acepta la cabecera opcional `Idempotency-Key` con un GUID. Si la conexión se corta y el cliente repite la
petición con la misma clave, recibe la venta original con 200 y no se crea otra. La misma clave con otros datos da 409.
La interfaz genera una clave por formulario y reintenta una vez si la API no responde.

## Pruebas

```powershell
dotnet test
```

Son pruebas de integración: levantan la API en memoria contra SQL Server real, en una base aparte (`OsmiozEntradas_Test`)
que se borra y se vuelve a crear con los scripts de `database/`. No hace falta configurar la clave JWT. Cubren, entre otros casos:

- 40 ventas simultáneas sobre un cupo de 5: se registran exactamente 5.
- El total y el vendedor enviados por el cliente se ignoran.
- Anular devuelve el cupo y solo funciona una vez, también con 10 anulaciones simultáneas.
- 20 envíos simultáneos con la misma clave de idempotencia crean una sola venta.
- Tras 5 fallos de login, el usuario queda bloqueado temporalmente.
- Cada vendedor ve solo sus ventas, y los roles se respetan en los endpoints.

GitHub Actions las ejecuta en cada push a `main` y en cada pull request, contra SQL Server 2022 en Docker.

Para usar otra instancia, define `OSMIOZ_TEST_CONNECTION` con su cadena de conexión.

## Decisiones

- **El cupo se calcula, no se guarda.** Disponibles = capacidad − entradas de ventas confirmadas. Anular una venta libera su cupo
  sin actualizar el evento, y no hay un contador que se pueda desajustar.
- **EF Core para consultas y Dapper para el procedimiento.** EF resuelve filtros, paginación y DTO en SQL; Dapper hace directa
  la llamada con parámetros de salida.
- **Anulación con un solo `UPDATE` condicionado** a que la venta siga confirmada: si dos coinciden, solo una modifica la fila.
- **La venta guarda el precio unitario del momento**, así un cambio de precio no altera ventas anteriores.
- **Roles separados.** El Admin no vende y el Vendedor no anula, como reparte el enunciado.
- **Los eventos inactivos o pasados se listan** con su estado, pero no se pueden vender.
- **Se puede anular una venta de un evento ya celebrado**, porque el enunciado no lo limita.
- **La capacidad no puede bajar de lo vendido.** La edición usa el mismo bloqueo que la venta.
- **Fechas en UTC** en la base y la API; la interfaz las muestra en la zona de `ZonaHoraria` (`America/Lima` por defecto).
- **El límite de login es por usuario y no por IP**, porque la interfaz llama a la API desde el servidor y todos los vendedores
  comparten su dirección. A cambio, alguien puede bloquear a otro usuario durante unos minutos fallando a propósito.
- **El JWT se guarda en una cookie `HttpOnly` cifrada** en la interfaz, fuera del alcance del JavaScript de la página.
- **Scripts SQL en vez de migraciones**, para que el esquema y el procedimiento se puedan revisar y ejecutar sin .NET.

## Pendiente

- **Límite de login compartido:** la cuenta de intentos vive en la memoria de la API. Con varias instancias haría falta un
  almacén común, como Redis.
- **HTTPS:** los perfiles de desarrollo usan HTTP para no depender de certificados locales. En producción es obligatorio.
- **Gestión de usuarios:** solo existen los de prueba.
