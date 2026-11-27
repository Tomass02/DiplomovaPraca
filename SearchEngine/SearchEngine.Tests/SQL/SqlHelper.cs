using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;

namespace SearchEngine.Tests.SQL;

internal static class SqlHelper
{
    /// <summary>
    /// Načíta existujúce hodnoty a pripraví hodnoty bez zhody.
    /// </summary>
    public static async Task<Dictionary<string, List<string>>> LoadQueriesAsync(
        string connectionString,
        IReadOnlyList<string> scenarios,
        int uniqueIdentifiersCount)
    {
        if (uniqueIdentifiersCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(uniqueIdentifiersCount), "Počet identifikátorov musí byť väčší ako nula.");

        var result = scenarios.ToDictionary(s => s, _ => new List<string>(), StringComparer.OrdinalIgnoreCase);
        var requested = new HashSet<string>(scenarios, StringComparer.OrdinalIgnoreCase);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT TOP (@uniqueIdentifiersCount) klient_id, cnum, rodne_cislo
            FROM [MAC].[dbo].[KLIENT]
            WHERE klient_id IS NOT NULL OR cnum IS NOT NULL OR rodne_cislo IS NOT NULL
            ORDER BY klient_id;
            """;
        command.CommandTimeout = 30;
        command.Parameters.Add("@uniqueIdentifiersCount", SqlDbType.Int).Value = uniqueIdentifiersCount;
        await using var reader = await command.ExecuteReaderAsync();

        // Hodnoty sa používajú opakovane v cykle, ale ich načítanie nie je súčasťou merania.
        while (await reader.ReadAsync())
        {
            if (requested.Contains("existing_id") && !reader.IsDBNull(0))
                result["existing_id"].Add(reader.GetString(0));
            if (requested.Contains("existing_cnum") && !reader.IsDBNull(1))
                result["existing_cnum"].Add(reader.GetString(1));
            if (requested.Contains("existing_rc") && !reader.IsDBNull(2))
                result["existing_rc"].Add(reader.GetString(2));
        }

        if (requested.Contains("missing_id")) result["missing_id"].Add("9999999999");
        if (requested.Contains("missing_cnum")) result["missing_cnum"].Add("9999999999");
        if (requested.Contains("missing_rc")) result["missing_rc"].Add("999999/9999");
        return result;
    }

    /// <summary>
    /// Načíta z databázy požadovaný počet jedinečných hodnôt pre scenár.
    /// </summary>
    public static async Task<List<SqlSearchRequest>> LoadSearchRequestAsync(
        string connectionString,
        string scenario,
        int uniqueIdentifiersCount)
    {
        if (uniqueIdentifiersCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(uniqueIdentifiersCount), "Počet identifikátorov musí byť väčší ako nula.");

        var top = uniqueIdentifiersCount.ToString(CultureInfo.InvariantCulture);
        var query = scenario switch
        {
            "rodne_cislo" => $"SELECT DISTINCT TOP ({top}) rodne_cislo FROM [MAC].[dbo].[KLIENT] WHERE rodne_cislo IS NOT NULL",
            "ico" => $"SELECT DISTINCT TOP ({top}) ico FROM [MAC].[dbo].[KLIENT] WHERE ico IS NOT NULL",
            "klient_id" => $"SELECT DISTINCT TOP ({top}) klient_id FROM [MAC].[dbo].[KLIENT] WHERE klient_id IS NOT NULL",
            "cnum" => $"SELECT DISTINCT TOP ({top}) cnum FROM [MAC].[dbo].[KLIENT] WHERE cnum IS NOT NULL",
            "ifo" => $"SELECT DISTINCT TOP ({top}) ifo FROM [MAC].[dbo].[KLIENT] WHERE ifo IS NOT NULL",
            "mobil" => $"SELECT DISTINCT TOP ({top}) kontakt FROM [MAC].[dbo].[KLIENT_KONTAKT] WHERE klient_kontakt_typ = 5 AND kontakt IS NOT NULL",
            "email" => $"SELECT DISTINCT TOP ({top}) kontakt FROM [MAC].[dbo].[KLIENT_KONTAKT] WHERE klient_kontakt_typ = 3 AND kontakt IS NOT NULL",
            "adresa" => $"""
                SELECT DISTINCT TOP ({top}) ulica, cislo, mesto
                FROM [MAC].[dbo].[KLIENT_ADRESA]
                WHERE ulica IS NOT NULL AND cislo IS NOT NULL AND mesto IS NOT NULL
                """,
            _ => throw new ArgumentException($"Neznámy vyhľadávací scenár '{scenario}'.", nameof(scenario))
        };

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = query;
        command.CommandTimeout = 30;
        await using var reader = await command.ExecuteReaderAsync();

        var requests = new List<SqlSearchRequest>();
        while (await reader.ReadAsync())
        {
            requests.Add(scenario == "adresa"
                ? new SqlSearchRequest(scenario, AddressStreet: reader.GetString(0), AddressNumber: reader.GetString(1))
                : new SqlSearchRequest(scenario, Value: reader.GetString(0)));
        }

        return requests;
    }

    /// <summary>
    /// Zavolá pSearchKlient s presne jedným kritériom a zaznamená výsledok merania.
    /// </summary>
    public static async Task<SqlFunctionalMeasurement> ExecuteSearchAsync(
        string connectionString,
        SqlSearchRequest request)
    {
        var stopwatch = Stopwatch.StartNew();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "[MAC].[dbo].[pSearchKlient]";
        command.CommandType = CommandType.StoredProcedure;
        command.CommandTimeout = SqlBenchmarkSettings.CommandTimeoutSeconds;
        AddParameters(command, request);

        await using var reader = await command.ExecuteReaderAsync();
        var values = new object[reader.FieldCount];
        var resultCount = 0;
        while (await reader.ReadAsync())
        {
            reader.GetValues(values);
            resultCount++;
        }

        stopwatch.Stop();
        return new SqlFunctionalMeasurement(
            0, request.Scenario, stopwatch.Elapsed.TotalMilliseconds, resultCount, "ok");
    }

    /// <summary>
    /// Spustí jednu fázu benchmarku s určeným počtom súbežných klientov.
    /// </summary>
    public static async Task RunPhaseAsync(
        string connectionString,
        string runId,
        string scenario,
        IReadOnlyList<string> values,
        int clients,
        TimeSpan duration,
        Stopwatch runClock,
        ConcurrentBag<SqlBenchmarkMeasurement> measurements,
        bool record)
    {
        if (duration <= TimeSpan.Zero) return;

        // Warm-up sa vykoná bez zápisu výsledkov, aby neovplyvnil namerané percentily.
        var phase = record ? "measure" : "warmup";
        var deadline = Stopwatch.GetTimestamp() + (long)(duration.TotalSeconds * Stopwatch.Frequency);
        var workers = Enumerable.Range(0, clients)
            .Select(worker => WorkerAsync(worker, connectionString, runId, scenario, values, clients,
                phase, deadline, runClock, measurements, record))
            .ToArray();
        await Task.WhenAll(workers);
    }

    /// <summary>
    /// Prevedie jednotlivé merania do CSV súboru vhodného na ďalšie spracovanie.
    /// </summary>
    public static string WriteCsv(IEnumerable<SqlBenchmarkMeasurement> measurements)
    {
        var builder = new StringBuilder("run_id,phase,clients,request_id,scenario,started_ms,connection_ms,latency_ms,outcome,result_count\n");
        foreach (var measurement in measurements.OrderBy(m => m.StartedMs))
        {
            builder.AppendJoin(',',
                measurement.RunId, measurement.Phase, measurement.Clients, measurement.RequestId,
                measurement.Scenario, Format(measurement.StartedMs), Format(measurement.ConnectionMs),
                Format(measurement.LatencyMs), measurement.Outcome, measurement.ResultCount?.ToString() ?? "");
            builder.AppendLine();
        }
        return builder.ToString();
    }

    /// <summary>
    /// Vytvorí CSV pre samostatný funkčný testovací scenár.
    /// </summary>
    public static string WriteFunctionalCsv(IEnumerable<SqlFunctionalMeasurement> measurements)
    {
        var builder = new StringBuilder("request_id,scenario,latency_ms,outcome,result_count,message\n");
        foreach (var measurement in measurements)
        {
            builder.AppendJoin(',',
                measurement.RequestId,
                measurement.Scenario,
                Format(measurement.LatencyMs),
                measurement.Outcome,
                measurement.ResultCount,
                measurement.Message ?? "");
            builder.AppendLine();
        }

        return builder.ToString();
    }

    // Jeden worker modeluje jedného uzavretého súbežného klienta.
    private static async Task WorkerAsync(
        int worker,
        string connectionString,
        string runId,
        string scenario,
        IReadOnlyList<string> values,
        int clients,
        string phase,
        long deadline,
        Stopwatch runClock,
        ConcurrentBag<SqlBenchmarkMeasurement> measurements,
        bool record)
    {
        var requestNumber = 0;
        while (Stopwatch.GetTimestamp() < deadline)
        {
            // Každý request náhodne vyberie identifikátor z dostupných hodnôt.
            var requestId = Interlocked.Increment(ref requestNumber);
            var value = values[Random.Shared.Next(values.Count)];
            var startedMs = runClock.Elapsed.TotalMilliseconds;
            var stopwatch = Stopwatch.StartNew();
            double? connectionMs = null;
            int? resultCount = null;
            var outcome = "ok";

            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                connectionMs = stopwatch.Elapsed.TotalMilliseconds;
                await using var command = connection.CreateCommand();
                command.CommandText = "[MAC].[dbo].[pSearchKlient]";
                command.CommandType = CommandType.StoredProcedure;
                command.CommandTimeout = SqlBenchmarkSettings.CommandTimeoutSeconds;
                AddParameters(command, scenario, value);

                await using var reader = await command.ExecuteReaderAsync();
                var buffer = new object[reader.FieldCount];
                var count = 0;

                // Číta sa celý výsledok, aby latencia zahŕňala aj prenos všetkých riadkov.
                while (await reader.ReadAsync())
                {
                    reader.GetValues(buffer);
                    count++;
                }
                resultCount = count;
            }
            catch (SqlException exception) when (exception.Number == -2)
            {
                outcome = "timeout";
            }
            catch (Exception exception)
            {
                outcome = "error";
                if (record) Console.Error.WriteLine($"{scenario} request failed: {exception.Message}");
            }
            finally
            {
                stopwatch.Stop();
                if (record)
                {
                    measurements.Add(new SqlBenchmarkMeasurement(runId, phase, clients, requestId, scenario,
                        startedMs, connectionMs, stopwatch.Elapsed.TotalMilliseconds, outcome, resultCount));
                }
            }
        }
    }

    // Nastaví parameter patriaci k scenáru; ostatné parametre zostanú NULL.
    private static void AddParameters(SqlCommand command, string scenario, string value)
    {
        object ico = DBNull.Value;
        object rc = DBNull.Value;
        object klientId = DBNull.Value;
        object cnum = DBNull.Value;
        object mobil = DBNull.Value;
        object email = DBNull.Value;
        object ifo = DBNull.Value;

        switch (scenario.ToLowerInvariant())
        {
            case "ico":
            case "existing_ico":
                ico = value;
                break;
            case "rodne_cislo":
            case "rc":
            case "existing_rc":
                rc = value;
                break;
            case "klient_id":
            case "id":
            case "existing_id":
                klientId = value;
                break;
            case "cnum":
            case "existing_cnum":
                cnum = value;
                break;
            case "mobil":
            case "telefon":
                mobil = value;
                break;
            case "email":
                email = value;
                break;
            case "ifo":
                ifo = value;
                break;
            case "meno_priezvisko":
            case "mesto":
                throw new ArgumentException(
                    $"Procedúra pSearchKlient nepodporuje samostatné vyhľadávanie podľa scenára '{scenario}'.",
                    nameof(scenario));
            case "adresa":
                throw new ArgumentException(
                    "Scenár 'adresa' vyžaduje súčasne ulicu a číslo domu; použite AddParameters s SqlSearchRequest.",
                    nameof(scenario));
            default:
                throw new ArgumentException($"Neznámy vyhľadávací scenár '{scenario}'.", nameof(scenario));
        }

        command.Parameters.Add("@ico", SqlDbType.VarChar, 20).Value = ico;
        command.Parameters.Add("@rc", SqlDbType.VarChar, 20).Value = rc;
        command.Parameters.Add("@klient_id", SqlDbType.VarChar, 20).Value = klientId;
        command.Parameters.Add("@cnum", SqlDbType.VarChar, 10).Value = cnum;
        command.Parameters.Add("@exact", SqlDbType.Int).Value = DBNull.Value;
        command.Parameters.Add("@mobil", SqlDbType.VarChar, 20).Value = mobil;
        command.Parameters.Add("@email", SqlDbType.VarChar, 100).Value = email;
        command.Parameters.Add("@adresaUlica", SqlDbType.VarChar, 100).Value = DBNull.Value;
        command.Parameters.Add("@adresaCDomu", SqlDbType.VarChar, 100).Value = DBNull.Value;
        command.Parameters.Add("@ifo", SqlDbType.NVarChar, 100).Value = ifo;
    }

    // Funkčné testy používajú rovnaké parametre, pričom @exact je vždy NULL.
    private static void AddParameters(SqlCommand command, SqlSearchRequest request)
    {
        command.Parameters.Add("@ico", SqlDbType.VarChar, 20).Value = request.Scenario == "ico" ? request.Value : DBNull.Value;
        command.Parameters.Add("@rc", SqlDbType.VarChar, 20).Value = request.Scenario == "rodne_cislo" ? request.Value : DBNull.Value;
        command.Parameters.Add("@klient_id", SqlDbType.VarChar, 20).Value = request.Scenario == "klient_id" ? request.Value : DBNull.Value;
        command.Parameters.Add("@cnum", SqlDbType.VarChar, 10).Value = request.Scenario == "cnum" ? request.Value : DBNull.Value;
        command.Parameters.Add("@exact", SqlDbType.Int).Value = DBNull.Value;
        command.Parameters.Add("@mobil", SqlDbType.VarChar, 20).Value = request.Scenario == "mobil" ? request.Value : DBNull.Value;
        command.Parameters.Add("@email", SqlDbType.VarChar, 100).Value = request.Scenario == "email" ? request.Value : DBNull.Value;
        command.Parameters.Add("@adresaUlica", SqlDbType.VarChar, 100).Value = request.AddressStreet ?? (object)DBNull.Value;
        command.Parameters.Add("@adresaCDomu", SqlDbType.VarChar, 100).Value = request.AddressNumber ?? (object)DBNull.Value;
        command.Parameters.Add("@ifo", SqlDbType.NVarChar, 100).Value = request.Scenario == "ifo" ? request.Value : DBNull.Value;
    }

    private static string Format(double? value) =>
        value?.ToString("F3", CultureInfo.InvariantCulture) ?? "";



    public static int GetUniqueIdentifiersCount()
    {
        var value = Environment.GetEnvironmentVariable("UNIQUE_IDENTIFIERS_COUNT");
        return int.TryParse(value, out var count) && count > 0 ? count : 1;
    }

    public static int GetRequestCount()
    {
        var value = Environment.GetEnvironmentVariable("REQUEST_COUNT");
        return int.TryParse(value, out var count) && count > 0 ? count : 1;
    }

    public static string GetConnectionString()
    {
        TestEnvironment.Load();
        var connectionString = Environment.GetEnvironmentVariable("SQL_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
            Assert.Inconclusive("Nastavte SQL_CONNECTION_STRING alebo nakonfigurujte testenv.json.");

        return connectionString!;
    }
}

internal sealed record SqlSearchRequest(
    string Scenario,
    string? Value = null,
    string? AddressStreet = null,
    string? AddressNumber = null);

internal sealed record SqlFunctionalMeasurement(
    int RequestId,
    string Scenario,
    double LatencyMs,
    int ResultCount,
    string Outcome,
    string? Message = null);

internal sealed record SqlBenchmarkMeasurement(
    string RunId, string Phase, int Clients, int RequestId, string Scenario,
    double StartedMs, double? ConnectionMs, double LatencyMs, string Outcome, int? ResultCount);

internal sealed record SqlBenchmarkSettings(
    IReadOnlyList<string> Scenarios,
    IReadOnlyList<int> ClientCounts,
    int UniqueIdentifiersCount,
    TimeSpan Warmup,
    TimeSpan Duration,
    string OutputDirectory)
{
    public const int CommandTimeoutSeconds = 5;

    /// <summary>
    /// Načíta nastavenia benchmarku z premenných prostredia alebo použije pilotné predvolené hodnoty.
    /// </summary>
    public static SqlBenchmarkSettings FromEnvironment() => new(
        ParseList("SQL_SCENARIOS", new[] { "existing_id", "missing_id", "existing_cnum", "existing_rc" }),
        ParseList("SQL_CLIENTS", new[] { "1", "5", "10", "50" }).Select(int.Parse).ToArray(),
        ParsePositiveInt("SQL_UNIQUE_IDENTIFIERS_COUNT",
            ParsePositiveInt("UNIQUE_IDENTIFIERS_COUNT", 1)),
        TimeSpan.FromSeconds(ParseDouble("PERF_SQL_WARMUP_SECONDS", 2)),
        TimeSpan.FromSeconds(ParseDouble("PERF_SQL_DURATION_SECONDS", 10)),
        Environment.GetEnvironmentVariable("PERF_SQL_OUTPUT_DIRECTORY") ?? "artifacts/sql-benchmark");

    private static string[] ParseList(string name, string[] fallback) =>
        (Environment.GetEnvironmentVariable(name) ?? string.Join(',', fallback))
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static double ParseDouble(string name, double fallback) =>
        double.TryParse(Environment.GetEnvironmentVariable(name), NumberStyles.Float,
            CultureInfo.InvariantCulture, out var value) && value >= 0 ? value : fallback;

    private static int ParsePositiveInt(string name, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), out var value) && value > 0 ? value : fallback;
}
