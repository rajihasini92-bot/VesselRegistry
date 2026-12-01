using VesselRegistry.DataGeneration;
using VesselRegistry.Domain;
using VesselRegistry.Export;
using VesselRegistry.Import;
using VesselRegistry.Reporting;

namespace VesselRegistry.App;

/// <summary>Orchestrates import → reporting → export; owns no business rules itself.</summary>
public sealed class FleetApplication(
    IFleetImporter importer,
    Func<Fleet, IFleetReportService> reportServiceFactory,
    Func<string, IReportExportService> exportServiceFactory,
    TextWriter output)
{
    public async Task<int> RunAsync(CommandLineOptions options, CancellationToken cancellationToken = default)
    {
        switch (options.Command)
        {
            case AppCommand.Help:
                output.WriteLine(CommandLineOptions.Usage);
                return 0;
            case AppCommand.GenerateData:
                var (v, e, j) = await new SyntheticFleetGenerator(options.AsOf).WriteAsync(options.DataDirectory, cancellationToken);
                output.WriteLine($"Generated {v} vessel, {e} equipment and {j} job rows (incl. deliberate bad rows) in {options.DataDirectory}");
                return 0;
            default:
                return await ReportAsync(options, cancellationToken);
        }
    }

    private async Task<int> ReportAsync(CommandLineOptions options, CancellationToken cancellationToken)
    {
        var fleet = new Fleet();
        var summary = await importer.ImportAsync(options.DataDirectory, fleet, cancellationToken);

        output.WriteLine($"Imported {summary.VesselsImported} vessels, {summary.EquipmentImported} equipment items, " +
                         $"{summary.JobsImported} maintenance jobs from {Path.GetFullPath(options.DataDirectory)}");
        if (summary.Issues.Count > 0)
        {
            output.WriteLine($"Rejected {summary.Issues.Count} invalid row(s):");
            foreach (var issue in summary.Issues)
                output.WriteLine($"   - {issue}");
        }

        var reports = reportServiceFactory(fleet);
        var exporter = exportServiceFactory(options.OutputDirectory);
        var printer = new ConsoleReportPrinter(output);
        var written = new List<string>();

        async Task Emit<TRow>(Report<TRow> report)
        {
            printer.Print(report);
            written.AddRange(await exporter.ExportAsync(report, cancellationToken));
        }

        await Emit(reports.OverdueJobsByVessel(options.AsOf));
        await Emit(reports.MaintenanceCostByVesselAndMonth(options.AsOf));
        await Emit(reports.TopCostliestEquipment(options.AsOf));
        await Emit(reports.VesselsDueForDryDock(options.AsOf));

        output.WriteLine();
        output.WriteLine($"Exported {written.Count} file(s) to {Path.GetFullPath(options.OutputDirectory)}:");
        foreach (var path in written.Order(StringComparer.Ordinal))
            output.WriteLine($"   {Path.GetFileName(path)}");

        return 0;
    }
}
