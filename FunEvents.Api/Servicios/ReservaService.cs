using Microsoft.EntityFrameworkCore;

namespace FunEvents.Api.Servicios;

public enum EstadoReserva { Creada, Repetida, NoEncontrado, SinEntradas }

public record ResultadoReserva(EstadoReserva Estado, string? Mensaje = null);

public class ReservaService(FunEventsDbContext db)
{
    public async Task<ResultadoReserva> ReservarAsync(
        string codigoEvento, string codigoUsuario, int cantidad)
    {
        if (!await db.Eventos.AnyAsync(e => e.Codigo == codigoEvento))
        {
            return new(EstadoReserva.NoEncontrado, "El evento no existe.");
        }

        if (!await db.Usuarios.AnyAsync(e => e.Codigo == codigoUsuario))
        {
            return new(EstadoReserva.NoEncontrado, "El usuario no existe.");
        }

        return new(EstadoReserva.Creada); // provisional
    }
}