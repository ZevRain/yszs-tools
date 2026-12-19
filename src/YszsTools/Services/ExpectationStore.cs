using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using YszsTools.Models;

namespace YszsTools.Services;

public static class ExpectationStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string DataPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YszsTools",
        "expectation-data.json");

    public static List<ExpectationRecord> Load()
    {
        try
        {
            if (!File.Exists(DataPath))
                return new List<ExpectationRecord>();

            var records = JsonSerializer.Deserialize<List<ExpectationRecord>>(
                File.ReadAllText(DataPath),
                SerializerOptions);

            return records?
                .Where(record => record is not null)
                .ToList() ?? new List<ExpectationRecord>();
        }
        catch
        {
            return new List<ExpectationRecord>();
        }
    }

    public static void Save(IEnumerable<ExpectationRecord> records)
    {
        try
        {
            var directory = Path.GetDirectoryName(DataPath);
            if (string.IsNullOrEmpty(directory))
                return;

            Directory.CreateDirectory(directory);
            var json = JsonSerializer.Serialize(records.ToList(), SerializerOptions);
            var temporaryPath = DataPath + ".tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, DataPath, true);
        }
        catch
        {
            // Persistence is best-effort; the in-memory records still work.
        }
    }
}
