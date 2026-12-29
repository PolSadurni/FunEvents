# FunEvents

Sistema de venta de entradas para eventos de entretenimiento. El repositorio contiene dos partes:

1. **Arquitectura general** del sistema completo, en [ARQUITECTURA.md](ARQUITECTURA.md).
2. **Prototipo** de la reserva de entradas: una API web y un cliente de consola que la usa.

El prototipo implementa solo el núcleo del sistema: reservar entradas sin vender nunca más de las que hay y sin duplicar una compra si se repite la petición.

## Tecnologías

.NET 10, ASP.NET Core Minimal APIs, Entity Framework Core, PostgreSQL y Aspire.

## Requisitos

- [SDK de .NET 10](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) en marcha

No hace falta instalar PostgreSQL: Aspire lo arranca en un contenedor.

## Cómo ejecutarlo

Desde la raíz del repositorio:

1. Arrancar la base de datos y la API:

   ```
   dotnet run --project FunEvents.AppHost
   ```

   La consola muestra el enlace al panel de Aspire. La primera vez tarda más, porque descarga la imagen de PostgreSQL. Si el navegador avisa del certificado, se puede instalar el de desarrollo con `dotnet dev-certs https --trust`.

2. Cuando `api` aparezca en *Running*, abrir otra terminal y lanzar el cliente:

   ```
   dotnet run --project FunEvents.Cliente
   ```

3. Introducir los datos de prueba, por ejemplo `CONC-001`, `USR-001` y `2`.

La API escucha en `http://localhost:5066`. También se puede probar sin el cliente con las peticiones de [pruebas.http](FunEvents.Api/pruebas.http).

## Datos de prueba

Se crean al arrancar:

| Tipo | Código | Entradas disponibles |
|---|---|---|
| Evento | `CONC-001` | 100 |
| Evento | `TEAT-001` | 3 |
| Usuario | `USR-001` | |

## Estructura

| Proyecto | Contenido |
|---|---|
| `FunEvents.Api` | API web: endpoint, `ReservaService` y acceso a datos |
| `FunEvents.Cliente` | Cliente de consola, con reintentos |
| `FunEvents.Tests` | Tests de integración con xUnit |
| `FunEvents.AppHost` | Orquestación con Aspire: arranca PostgreSQL y la API |
| `FunEvents.ServiceDefaults` | Configuración común de Aspire: telemetría y comprobaciones de estado |

## API

### `POST /reservas`

```http
POST /reservas
Content-Type: application/json
Idempotency-Key: 11111111-1111-1111-1111-111111111111

{
  "codigoEvento": "CONC-001",
  "codigoUsuario": "USR-001",
  "cantidad": 2
}
```

`Idempotency-Key` es obligatoria: un GUID que genera el cliente, uno por compra.

| Caso | Respuesta |
|---|---|
| Reserva creada | 201 con la reserva |
| Petición repetida (misma clave) | 200 con la reserva original |
| Datos incorrectos (cantidad fuera de 1 a 10, códigos vacíos o sin clave) | 400 con un mensaje por error |
| Evento o usuario inexistente | 404 |
| No quedan entradas suficientes | 409 |

## Tests

Con Docker en marcha:

```
dotnet test FunEvents.Tests
```

Arrancan la API con un PostgreSQL real y comprueban la concurrencia, la idempotencia y la validación.

## Decisiones principales

- **La base de datos decide la venta.** La disponibilidad se comprueba y se descuenta en un único `UPDATE`. Si dos personas piden la última entrada a la vez, PostgreSQL bloquea la fila y solo una la consigue.
- **Descuento y reserva en una transacción.** Se guardan las dos cosas o ninguna, de modo que un fallo intermedio no hace perder entradas.
- **Idempotencia.** Si la respuesta se pierde y el cliente reintenta con la misma clave, recibe la reserva que ya tenía. Un índice único lo garantiza aunque las dos peticiones lleguen a la vez.
- **La lógica está en `ReservaService`.** El endpoint solo valida la entrada y traduce el resultado a un código HTTP.
- **`EnsureCreated` en lugar de migraciones.** Es suficiente porque la base de datos se crea de cero en cada arranque. En producción se usarían migraciones.

## Limitaciones

Quedan fuera del prototipo a propósito:

- Pago, caducidad de las reservas, butacas numeradas y autenticación. Su diseño está en [ARQUITECTURA.md](ARQUITECTURA.md).
- Persistencia entre ejecuciones: los datos se pierden al detener Aspire.
- Si se reutiliza una clave con datos distintos, se devuelve la reserva original. Una versión más estricta lo rechazaría con un error.
