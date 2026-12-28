namespace FunEvents.Api.Datos
{
    public class Reserva
    {
        public required Guid Id { get; set; }
        public required string CodigoEvento { get; set; }
        public required string CodigoUsuario { get; set; }
        public required int Cantidad { get; set; }
        public required DateTime FechaCreacion { get; set; }
        public required Guid ClaveIdempotencia { get; set; }
    }
}
