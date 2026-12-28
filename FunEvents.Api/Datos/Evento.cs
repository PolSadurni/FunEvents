namespace FunEvents.Api.Datos
{
    public class Evento
    {
        public required string Codigo { get; set; }
        public required string Nombre { get; set; }
        public DateTime Fecha { get; set; }
        public int Disponibles { get; set; }
    }
}
