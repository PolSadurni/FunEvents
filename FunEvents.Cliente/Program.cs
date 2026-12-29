using System.Net;
using System.Net.Http.Json;
using static System.Runtime.InteropServices.JavaScript.JSType;

using var http = new HttpClient
{
    BaseAddress = new Uri("http://localhost:5066"),
    Timeout = TimeSpan.FromSeconds(5)
};

Console.Write("Código de evento: ");
var codigoEvento = Console.ReadLine();
while (string.IsNullOrWhiteSpace(codigoEvento))
{
    Console.WriteLine("Introduzca un código de evento válido: ");
    codigoEvento = Console.ReadLine();
}

Console.Write("Código de usuario: ");
var codigoUsuario = Console.ReadLine();
while (string.IsNullOrWhiteSpace(codigoUsuario))
{
    Console.WriteLine("Introduzca un código de usuario válido: ");
    codigoUsuario = Console.ReadLine();
}

Console.Write("Cantidad: ");
int cantidad;
var cantidadIntroducida = Console.ReadLine();
while (!int.TryParse(cantidadIntroducida, out cantidad))
{
    Console.WriteLine("Introduzca una cantidad válida: ");
    cantidadIntroducida = Console.ReadLine();
}

var clave = Guid.NewGuid(); // una por compra
const int maxIntentos = 3;
HttpResponseMessage? respuesta = null;

for (var intento = 1; respuesta is null && intento <= maxIntentos; intento++)
{
    using var peticion = new HttpRequestMessage(HttpMethod.Post, "/reservas")
    {
        Content = JsonContent.Create(new { codigoEvento, codigoUsuario, cantidad })
    };
    peticion.Headers.Add("Idempotency-Key", clave.ToString());

    try
    {
        respuesta = await http.SendAsync(peticion);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        if (intento != maxIntentos)
        {
            Console.WriteLine($"Intento {intento}/{maxIntentos} La petición ha fallado, se volverá a intentar en 2s.");
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
        else 
        {
            Console.WriteLine($"Intento {intento}/{maxIntentos} La petición ha fallado.");
        }
        
    }
}

if (respuesta == null)
{
    Console.WriteLine("La petición ha fallado en todos sus intentos, fin de la ejecución.");
    return;
}

var cuerpo = await respuesta.Content.ReadAsStringAsync();

switch (respuesta.StatusCode)
{
    case HttpStatusCode.OK:
        Console.WriteLine("Esta reserva ya estaba hecha.");
        Console.WriteLine(cuerpo);
        break;
    case HttpStatusCode.Created:
        Console.WriteLine("Entrada/s reservada/s correctamente.");
        Console.WriteLine(cuerpo);
        break;
    case HttpStatusCode.NotFound:
        Console.WriteLine("No encontrado.");
        Console.WriteLine(cuerpo);
        break;
    case HttpStatusCode.BadRequest:
        Console.WriteLine("Petición incorrecta.");
        Console.WriteLine(cuerpo);
        break;
    case HttpStatusCode.Conflict:
        Console.WriteLine("Conflicto.");
        Console.WriteLine(cuerpo);
        break;
    case HttpStatusCode.InternalServerError:
        Console.WriteLine("Error del servidor.");
        Console.WriteLine(cuerpo);
        break;
    default:
        Console.WriteLine($"Error inesperado: {(int)respuesta.StatusCode}");
        Console.WriteLine(cuerpo);
        break;
}