using System.Runtime.CompilerServices;
using VesselRegistry.Common;
using VesselRegistry.Domain;

namespace VesselRegistry.Import;

public interface ICsvFileReader
{
    /// <summary>Streams data rows lazily; a missing required header column is fatal for the file.</summary>
    /// <exception cref="CsvValidationException">The header row is missing or lacks a required column.</exception>
    IAsyncEnumerable<CsvRow> ReadAsync(string path, IReadOnlyCollection<string> requiredColumns, CancellationToken cancellationToken = default);
}

public sealed class CsvFileReader : ICsvFileReader
{
    public async IAsyncEnumerable<CsvRow> ReadAsync(
        string path,
        IReadOnlyCollection<string> requiredColumns,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var fileName = Path.GetFileName(path);
        using var reader = new StreamReader(path);

        var headerLine = await reader.ReadLineAsync(cancellationToken)
            ?? throw new CsvValidationException(fileName, 1, "<header>", "file is empty");
        var headers = CsvText.SplitLine(headerLine).Select(h => h.Trim().ToLowerInvariant()).ToArray();

        var missing = requiredColumns.Except(headers, StringComparer.OrdinalIgnoreCase).ToList();
        if (missing.Count > 0)
            throw new CsvValidationException(fileName, 1, string.Join("|", missing), "required column(s) missing from header");

        var lineNumber = 1;
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#')) continue;

            var values = CsvText.SplitLine(line);
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headers.Length; i++)
                fields[headers[i]] = i < values.Count ? values[i] : string.Empty;

            yield return new CsvRow(fileName, lineNumber, fields);
        }
    }
}
