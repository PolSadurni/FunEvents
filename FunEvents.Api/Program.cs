var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDbContext<FunEventsDbContext>("funeventsdb");

var app = builder.Build();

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