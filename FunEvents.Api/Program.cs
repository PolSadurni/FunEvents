using FunEvents.Api.Datos;
using FunEvents.Api.Servicios;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddScoped<ReservaService>();
builder.AddNpgsqlDbContext<FunEventsDbContext>("funeventsdb");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // 1. Pedir el DbContext
    var db = scope.ServiceProvider.GetRequiredService<FunEventsDbContext>();

    // 2. Crear las tablas
    await db.Database.EnsureCreatedAsync();

    // 3. Insertar los datos solo si no hay eventos
    if (!await db.Eventos.AnyAsync())
    {
        db.Eventos.Add(new Evento
        {
            Codigo = "CONC-001",
            Nombre = "Concierto de prueba",
            Fecha = new DateTime(2027, 6, 15, 20, 0, 0, DateTimeKind.Utc),
            Disponibles = 100
        });

        db.Eventos.Add(new Evento
        {
            Codigo = "TEAT-001",
            Nombre = "Obra de teatro de prueba",
            Fecha = new DateTime(2027, 6, 15, 20, 0, 0, DateTimeKind.Utc),
            Disponibles = 3
        });

        db.Usuarios.Add(new Usuario
        {
            Codigo = "USR-001",
            Nombre = "Pol Sadurní"

        });

        await db.SaveChangesAsync();
    }
}

app.MapDefaultEndpoints();

app.MapPost("/reservas", async ([FromHeader(Name = "Idempotency-Key")] Guid? clave, ReservaRequest peticion, ReservaService servicio) =>
{
    var errores = new Dictionary<string, string[]>();

    if (peticion.Cantidad < 1 || peticion.Cantidad > 10)
    {
        errores["cantidad"] = ["La cantidad debe estar entre 1 y 10."];
    }

    if (string.IsNullOrWhiteSpace(peticion.CodigoUsuario))
    {
        errores["codigoUsuario"] = ["El código de usuario no puede estar vacío."];
    }

    if (string.IsNullOrWhiteSpace(peticion.CodigoEvento))
    {
        errores["codigoEvento"] = ["El código de evento no puede estar vacío."];
    }

    if (!clave.HasValue)
    {
        errores["claveIdem"] = ["La clave de idempotencia no puede estar vacía."];
    }

    if (errores.Count > 0)
    {
        return Results.ValidationProblem(errores);
    }

    var resultado = await servicio.ReservarAsync(
    peticion.CodigoEvento, peticion.CodigoUsuario, peticion.Cantidad, clave!.Value);

    switch (resultado.Estado)
    {
        case EstadoReserva.Creada:
            return Results.Json(resultado.Reserva, statusCode: 201);
        case EstadoReserva.Repetida:
            return Results.Json(resultado.Reserva, statusCode: 200);
        case EstadoReserva.NoEncontrado:
            return Results.Problem(resultado.Mensaje, statusCode: 404);
        case EstadoReserva.SinEntradas:
            return Results.Problem(resultado.Mensaje, statusCode: 409);
        default:
            return Results.Problem("Estado no previsto.", statusCode: 500);
    }
});

app.Run();

record ReservaRequest(string CodigoEvento, string CodigoUsuario, int Cantidad);