using System.Text.Json;

namespace TransparenciaPuertoAdela.IntegrationTests;

public static class Json
{
    public static async Task<JsonElement> LeerAsync(this HttpResponseMessage r)
    {
        var texto = await r.Content.ReadAsStringAsync();
        return JsonDocument.Parse(texto).RootElement.Clone();
    }
}
