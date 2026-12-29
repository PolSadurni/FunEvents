using Microsoft.EntityFrameworkCore;
using FunEvents.Api.Datos;

namespace FunEvents.Api.Servicios;

public enum EstadoReserva { Creada, Repetida, NoEncontrado, SinEntradas }

public record ResultadoReserva(EstadoReserva Estado, string? Mensaje = null, Reserva? Reserva = null);

public class ReservaService(FunEventsDbContext db)
{
    public async Task<ResultadoReserva> ReservarAsync(string codigoEvento, string codigoUsuario, int cantidad)
    {
        var estrategia = db.Database.CreateExecutionStrategy();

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
                return new(EstadoReserva.SinEntradas, "No se dispone de las entradas solicitadas.");
            }

            var reserva = new Reserva
            {
                Id = Guid.NewGuid(),
                CodigoEvento = codigoEvento,
                CodigoUsuario = codigoUsuario,
                Cantidad = cantidad,
                FechaCreacion = DateTime.UtcNow,
                ClaveIdempotencia = Guid.NewGuid()

            };

            db.Reservas.Add(reserva);
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new ResultadoReserva(EstadoReserva.Creada, Reserva: reserva);
        });
    }
}