using FunEvents.Api.Datos;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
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
            Nombre = "Concierto de prueba",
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

app.MapPost("/reservas", (ReservaRequest peticion) =>
{

    if (peticion.Cantidad < 1 || peticion.Cantidad > 10 || string.IsNullOrWhiteSpace(peticion.CodigoUsuario) || string.IsNullOrWhiteSpace(peticion.CodigoEvento))
    {
        return Results.BadRequest();
    }

    return Results.Ok(peticion);
});

app.Run();

record ReservaRequest(string CodigoEvento, string CodigoUsuario, int Cantidad);