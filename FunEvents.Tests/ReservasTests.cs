using FunEvents.Api.Datos;
using System.Net;
using System.Net.Http.Json;

namespace FunEvents.Tests;

public class ReservasTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private Task<HttpResponseMessage> ReservarAsync(string codigoEvento, int cantidad, Guid clave)
    {

        string codigoUsuario = "USR-001";

        var peticion = new HttpRequestMessage(HttpMethod.Post, "/reservas")
        {
            Content = JsonContent.Create(new { codigoEvento, codigoUsuario, cantidad })
        };
        peticion.Headers.Add("Idempotency-Key", clave.ToString());

        return api.Http.SendAsync(peticion);
    }

    [Fact]
    public async Task Reservas_simultaneas_no_venden_de_mas()
    {
        var tareas = Enumerable.Range(0, 20)
            .Select(_ => ReservarAsync("TEAT-001", 1, Guid.NewGuid()));

        var respuestas = await Task.WhenAll(tareas);

        Assert.Equal(3, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(17, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Misma_clave_devuelve_la_misma_reserva()
    {
        var clave = Guid.NewGuid();

        var tareas = Enumerable.Range(0, 2)
            .Select(_ => ReservarAsync("CONC-001", 1, clave));

        var respuestas = await Task.WhenAll(tareas);

        Assert.Equal(1, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, respuestas.Count(r => r.StatusCode == HttpStatusCode.OK));

        var cuerpos = await Task.WhenAll(respuestas.Select(r => r.Content.ReadFromJsonAsync<ReservaCreada>()));
        Assert.Equal(cuerpos[0]!.Id, cuerpos[1]!.Id);
    }

    [Fact]
    public async Task Pedir_11_entradas_devuelve_bad_request()
    {
        var clave = Guid.NewGuid();

        var respuesta = await ReservarAsync("CONC-001", 11, clave);

        Assert.True(respuesta.StatusCode == HttpStatusCode.BadRequest);
    }

    record ReservaCreada(Guid Id);
}