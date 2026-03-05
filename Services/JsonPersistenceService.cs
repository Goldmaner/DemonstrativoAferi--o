using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DemonstrativoAferição.Models;

namespace DemonstrativoAferição.Services;

public class JsonPersistenceService
{
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public const string FileExtension = ".daf.json";
    public const string FileFilter = "Demonstrativo de Aferição (*.daf.json)|*.daf.json|Todos os arquivos (*.*)|*.*";

    public async Task SaveAsync(ProjectData data, string filePath)
    {
        data.SyncMonthCapacity();
        var json = JsonSerializer.Serialize(data, _options);
        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<ProjectData> LoadAsync(string filePath)
    {
        var json = await File.ReadAllTextAsync(filePath);
        var data = JsonSerializer.Deserialize<ProjectData>(json, _options)
            ?? throw new InvalidOperationException("Arquivo inválido ou corrompido.");
        data.SyncMonthCapacity();
        return data;
    }

    public void Save(ProjectData data, string filePath)
    {
        data.SyncMonthCapacity();
        var json = JsonSerializer.Serialize(data, _options);
        File.WriteAllText(filePath, json);
    }

    public ProjectData Load(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var data = JsonSerializer.Deserialize<ProjectData>(json, _options)
            ?? throw new InvalidOperationException("Arquivo inválido ou corrompido.");
        data.SyncMonthCapacity();
        return data;
    }
}
