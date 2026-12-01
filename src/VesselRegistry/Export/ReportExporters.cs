using System.Text.Json;
using System.Text.Json.Serialization;
using VesselRegistry.Common;
using VesselRegistry.Reporting;

namespace VesselRegistry.Export;

public interface IReportExporter
{
    string Format { get; }

    /// <returns>The path of the written file.</returns>
    Task<string> ExportAsync<TRow>(Report<TRow> report, string outputDirectory, CancellationToken cancellationToken = default);
}

public sealed class JsonReportExporter : IReportExporter
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Format => "json";

    public async Task<string> ExportAsync<TRow>(Report<TRow> report, string outputDirectory, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(outputDirectory, $"{report.Name}.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, report, Options, cancellationToken);
        return path;
    }
}

public sealed class CsvReportExporter : IReportExporter
{
    public string Format => "csv";

    public async Task<string> ExportAsync<TRow>(Report<TRow> report, string outputDirectory, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(outputDirectory, $"{report.Name}.csv");
        var columns = RowFormatter.Columns<TRow>();

        await using var writer = new StreamWriter(path);
        await writer.WriteLineAsync(CsvText.JoinLine(columns.Select(c => ToSnakeCase(c.Name))).AsMemory(), cancellationToken);
        foreach (var row in report.Rows)
            await writer.WriteLineAsync(CsvText.JoinLine(RowFormatter.Values(row, columns)).AsMemory(), cancellationToken);

        return path;
    }

    private static string ToSnakeCase(string name) => JsonNamingPolicy.SnakeCaseLower.ConvertName(name);
}
