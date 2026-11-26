using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace SearchEngine.Tests.SQL;

[TestClass]
[DoNotParallelize]
public sealed class SqlTests
{
    [TestInitialize]
    public void InitializeTestEnvironment()
    {
        TestEnvironment.Load();
    }

    /// <summary>Overí vyhľadanie klienta podľa rodného čísla.</summary>
    [TestMethod]
    public Task VyhladavaniePodlaRodnehoCislaAsync() => RunSearchScenarioAsync("rodne_cislo", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>Overí vyhľadanie klienta podľa IČO.</summary>
    [TestMethod]
    public Task VyhladavaniePodlaIcoAsync() => RunSearchScenarioAsync("ico", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>Overí vyhľadanie klienta podľa identifikátora klienta.</summary>
    [TestMethod]
    public Task VyhladavaniePodlaKlientIdAsync() => RunSearchScenarioAsync("klient_id", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>
    /// Overí vyhľadanie podľa ulice a čísla domu. Mesto procedúra neprijíma ako parameter.
    /// </summary>
    [TestMethod]
    public Task VyhladavaniePodlaUliceCislaAMestaAsync() => RunSearchScenarioAsync("adresa", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>Overí vyhľadanie klienta podľa CNUM.</summary>
    [TestMethod]
    public Task VyhladavaniePodlaCnumAsync() => RunSearchScenarioAsync("cnum", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>Overí vyhľadanie klienta podľa telefónneho čísla.</summary>
    [TestMethod]
    public Task VyhladavaniePodlaTelefonuAsync() => RunSearchScenarioAsync("mobil", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>Overí vyhľadanie klienta podľa e-mailu.</summary>
    [TestMethod]
    public Task VyhladavaniePodlaEmailuAsync() => RunSearchScenarioAsync("email", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>Overí vyhľadanie klienta podľa IFO.</summary>
    [TestMethod]
    public Task VyhladavaniePodlaIfoAsync() => RunSearchScenarioAsync("ifo", GetUniqueIdentifiersCount(), GetRequestCount());

    /// <summary>
    /// Spustí pilotné meranie vyhľadávania klientov cez SQL procedúru.
    /// </summary>
    [TestMethod]
    public async Task RunSqlSearchBenchmarkAsync()
    {
        var connectionString = GetConnectionString();
        var settings = SqlBenchmarkSettings.FromEnvironment();
        var runId = $"sql-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmssfff}";
        var outputDirectory = Path.GetFullPath(settings.OutputDirectory);
        Directory.CreateDirectory(outputDirectory);
        var outputPath = Path.Combine(outputDirectory, $"{runId}-requests.csv");

        // Hodnoty dopytov sa načítajú pred meraním.
        var queries = await SqlHelper.LoadQueriesAsync(
            connectionString, settings.Scenarios, settings.UniqueIdentifiersCount);
        var measurements = new ConcurrentBag<SqlBenchmarkMeasurement>();
        var runClock = Stopwatch.StartNew();

        // Warm-up pripraví connection pool a cache SQL Servera; jeho výsledky sa nezapisujú.
        // Meraná fáza nasleduje po warm-upe a jej latencie sa ukladajú do CSV.
        foreach (var clients in settings.ClientCounts)
        {
            foreach (var scenario in settings.Scenarios)
            {
                if (!queries.TryGetValue(scenario, out var values) || values.Count == 0)
                    Assert.Fail($"No database value was found for scenario '{scenario}'.");

                await SqlHelper.RunPhaseAsync(connectionString, runId, scenario, values, clients,
                    settings.Warmup, runClock, measurements, record: false);
                await SqlHelper.RunPhaseAsync(connectionString, runId, scenario, values, clients,
                    settings.Duration, runClock, measurements, record: true);
            }
        }

        // Surové výsledky sa uložia až po dokončení všetkých meraných fáz.
        await File.WriteAllTextAsync(outputPath, SqlHelper.WriteCsv(measurements), Encoding.UTF8);
        Console.WriteLine($"SQL benchmark CSV: {outputPath}");
        Console.WriteLine($"Requests: {measurements.Count}");
    }

    private static async Task RunSearchScenarioAsync(
        string scenario,
        int uniqueIdentifiersCount,
        int requestCount)
    {
        if (requestCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestCount), "Počet requestov musí byť väčší ako nula.");

        var connectionString = GetConnectionString();
        var measurements = new List<SqlFunctionalMeasurement>();

        try
        {
            var requests = await SqlHelper.LoadSearchRequestAsync(
                connectionString, scenario, uniqueIdentifiersCount);

            Assert.IsGreaterThan(0, requests.Count,
                $"Pre scenár '{scenario}' neboli nájdené testovacie dáta.");

            // Pri väčšom počte requestov sa hodnoty vyberajú cyklicky zo zoznamu identifikátorov.
            for (var index = 0; index < requestCount; index++)
            {
                var measurement = await SqlHelper.ExecuteSearchAsync(
                    connectionString, requests[index % requests.Count]);
                measurements.Add(measurement with { RequestId = index + 1 });

                Assert.IsGreaterThan(0, measurement.ResultCount,
                    $"Vyhľadávanie podľa scenára '{scenario}' nevrátilo žiadny výsledok.");
            }
        }
        finally
        {
            await WriteFunctionalCsvAsync(scenario, measurements);
        }
    }

    private static async Task WriteFunctionalCsvAsync(
        string scenario,
        IEnumerable<SqlFunctionalMeasurement> measurements)
    {
        var settings = SqlBenchmarkSettings.FromEnvironment();
        var outputDirectory = Path.GetFullPath(settings.OutputDirectory);
        Directory.CreateDirectory(outputDirectory);
        var runId = $"sql-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmssfff}";
        var outputPath = Path.Combine(outputDirectory, $"{scenario}-{runId}.csv");

        await File.WriteAllTextAsync(outputPath, SqlHelper.WriteFunctionalCsv(measurements), Encoding.UTF8);
        Console.WriteLine($"SQL scenario CSV: {outputPath}");
    }

    private static async Task WriteUnsupportedScenarioCsvAsync(string scenario, string message)
    {
        await WriteFunctionalCsvAsync(scenario, new[]
        {
            new SqlFunctionalMeasurement(0, scenario, 0, 0, "inconclusive", message)
        });
    }

    private static int GetUniqueIdentifiersCount()
    {
        var value = Environment.GetEnvironmentVariable("UNIQUE_IDENTIFIERS_COUNT")
            ?? Environment.GetEnvironmentVariable("SQL_UNIQUE_IDENTIFIERS_COUNT");
        return int.TryParse(value, out var count) && count > 0 ? count : 1;
    }

    private static int GetRequestCount()
    {
        var value = Environment.GetEnvironmentVariable("REQUEST_COUNT")
            ?? Environment.GetEnvironmentVariable("SQL_REQUEST_COUNT");
        return int.TryParse(value, out var count) && count > 0 ? count : 1;
    }

    private static string GetConnectionString()
    {
        TestEnvironment.Load();
        var connectionString = Environment.GetEnvironmentVariable("SQL_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
            Assert.Inconclusive("Nastavte SQL_CONNECTION_STRING alebo nakonfigurujte testenv.json.");

        return connectionString!;
    }
}
