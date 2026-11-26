using System.Text.Json;

namespace SearchEngine.Tests;

internal static class TestEnvironment
{
    /// <summary>
    /// Načíta lokálne testovacie premenné bez prepísania už nastavenej hodnoty.
    /// </summary>
    public static void Load(string fileName = "testenv.json")
    {
        var path = Path.Combine(AppContext.BaseDirectory, fileName);
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(path))
                ?? throw new InvalidOperationException($"Environment file '{path}' is empty.");

            // Premenné nastavené v CI alebo v shelli majú prednosť pred lokálnym súborom.
            foreach (var (name, element) in values)
            {
                if (string.IsNullOrWhiteSpace(name) || element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                {
                    continue;
                }

                var value = element.ValueKind == JsonValueKind.String
                    ? element.GetString()
                    : element.GetRawText();

                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                Environment.SetEnvironmentVariable(
                    name,
                    Environment.GetEnvironmentVariable(name) ?? value);
            }
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"Environment file '{path}' contains invalid JSON.", exception);
        }
    }
}
