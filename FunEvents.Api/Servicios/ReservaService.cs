using FunEvents.Api.Datos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FunEvents.Api.Servicios;

public enum EstadoReserva { Creada, Repetida, NoEncontrado, SinEntradas, Error }

public record ResultadoReserva(EstadoReserva Estado, string? Mensaje = null, Reserva? Reserva = null);

public class ReservaService(FunEventsDbContext db)
{
    public async Task<ResultadoReserva> ReservarAsync(string codigoEvento, string codigoUsuario, int cantidad, Guid claveIdem)
    {
        try
        {
            var estrategia = db.Database.CreateExecutionStrategy();

            var existente = await BuscarPorClaveAsync(claveIdem);

            if (existente is not null)
            {
                return new(EstadoReserva.Repetida, Reserva: existente);
            }

            if (!await db.Eventos.AnyAsync(e => e.Codigo == codigoEvento))
            {
                return new(EstadoReserva.NoEncontrado, "El evento no existe.");
            }

            if (!await db.Usuarios.AnyAsync(e => e.Codigo == codigoUsuario))
            {
                return new(EstadoReserva.NoEncontrado, "El usuario no existe.");
            }

            return await estrategia.ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear();
                await using var transaccion = await db.Database.BeginTransactionAsync();

                var filas = await db.Eventos
                    .Where(e => e.Codigo == codigoEvento && e.Disponibles >= cantidad)
                    .ExecuteUpdateAsync(s => s.SetProperty(
                        e => e.Disponibles, e => e.Disponibles - cantidad));

                if (filas == 0)
                {
                    var existentePrevia = await BuscarPorClaveAsync(claveIdem);

                    if (existentePrevia is not null)
                    {
                        return new(EstadoReserva.Repetida, Reserva: existentePrevia);
                    }

                    return new(EstadoReserva.SinEntradas, "No se dispone de las entradas solicitadas.");
                }

                var reserva = new Reserva
                {
                    Id = Guid.NewGuid(),
                    CodigoEvento = codigoEvento,
                    CodigoUsuario = codigoUsuario,
                    Cantidad = cantidad,
                    FechaCreacion = DateTime.UtcNow,
                    ClaveIdempotencia = claveIdem

                };

                db.Reservas.Add(reserva);
                await db.SaveChangesAsync();
                await transaccion.CommitAsync();

                return new ResultadoReserva(EstadoReserva.Creada, Reserva: reserva);
            });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            var existente = await BuscarPorClaveAsync(claveIdem);

            if (existente is not null)
            {
                return new(EstadoReserva.Repetida, Reserva: existente);
            }

            return new ResultadoReserva(EstadoReserva.Error);
        }
    }

    private Task<Reserva?> BuscarPorClaveAsync(Guid clave)
    {
        return db.Reservas.AsNoTracking().FirstOrDefaultAsync(r => r.ClaveIdempotencia == clave);
    }
}