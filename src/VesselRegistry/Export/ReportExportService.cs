using VesselRegistry.Domain;
using VesselRegistry.Reporting;

namespace VesselRegistry.Export;

public interface IReportExportService
{
    Task<IReadOnlyList<string>> ExportAsync<TRow>(Report<TRow> report, CancellationToken cancellationToken = default);
}

/// <summary>Writes each report in every registered format, translating I/O failures into <see cref="ReportExportException"/>.</summary>
public sealed class ReportExportService(string outputDirectory, IEnumerable<IReportExporter> exporters) : IReportExportService
{
    private readonly IReadOnlyList<IReportExporter> _exporters = exporters.ToList();

    public async Task<IReadOnlyList<string>> ExportAsync<TRow>(Report<TRow> report, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputDirectory);
        var tasks = _exporters.Select(async exporter =>
        {
            try
            {
                return await exporter.ExportAsync(report, outputDirectory, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                throw new ReportExportException(report.Name, exporter.Format, ex);
            }
        });

        return await Task.WhenAll(tasks);
    }
}
