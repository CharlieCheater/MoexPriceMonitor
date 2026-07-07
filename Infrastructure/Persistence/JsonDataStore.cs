using System.IO;
using System.Text.Json;
using PriceMonitor.Application.Interfaces;
using PriceMonitor.Domain.Models;

namespace PriceMonitor.Infrastructure.Persistence;

public class JsonDataStore : IDataStore
{
    private readonly string _dataPath;

    public JsonDataStore()
    {
        _dataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PriceMonitor", "data.json");
    }

    public AppData Load()
    {
        try
        {
            var dir = Path.GetDirectoryName(_dataPath)!;
            Directory.CreateDirectory(dir);
            if (File.Exists(_dataPath))
            {
                var json = File.ReadAllText(_dataPath);
                return JsonSerializer.Deserialize<AppData>(json) ?? new AppData();
            }
        }
        catch { }
        return new AppData();
    }

    public void Save(AppData data)
    {
        var dir = Path.GetDirectoryName(_dataPath)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_dataPath, json);
    }
}
