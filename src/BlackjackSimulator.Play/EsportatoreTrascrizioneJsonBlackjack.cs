using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlackjackSimulator.Play;

public static class EsportatoreTrascrizioneJsonBlackjack
{
    private static readonly JsonSerializerOptions Opzioni = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string Serializza(TrascrizioneSessioneBlackjack trascrizione)
    {
        ArgumentNullException.ThrowIfNull(trascrizione);
        return JsonSerializer.Serialize(trascrizione, Opzioni);
    }

    public static void Scrivi(string percorso, TrascrizioneSessioneBlackjack trascrizione)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);
        ArgumentNullException.ThrowIfNull(trascrizione);

        string percorsoCompleto = Path.GetFullPath(percorso);
        string? cartella = Path.GetDirectoryName(percorsoCompleto);
        if (!string.IsNullOrEmpty(cartella))
        {
            Directory.CreateDirectory(cartella);
        }

        File.WriteAllText(percorsoCompleto, Serializza(trascrizione));
    }
}
