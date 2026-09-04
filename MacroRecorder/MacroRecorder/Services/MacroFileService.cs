using System.IO;
using System.Text.Json;
using MacroRecorder.Models;

namespace MacroRecorder.Services;

/// <summary>Sérialise et charge des macros au format JSON sur le disque.</summary>
public static class MacroFileService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    public static void Save(string path, Macro macro)
    {
        string json = JsonSerializer.Serialize(macro, SerializerOptions);
        File.WriteAllText(path, json);
    }

    public static Macro Load(string path)
    {
        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Macro>(json, SerializerOptions)
               ?? throw new InvalidDataException("Le fichier de macro est invalide ou corrompu.");
    }
}
