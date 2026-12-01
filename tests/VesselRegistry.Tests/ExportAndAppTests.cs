using System.Text.Json;
using VesselRegistry.App;
using VesselRegistry.Export;
using VesselRegistry.Import;
using VesselRegistry.Reporting;

namespace VesselRegistry.Tests;

public sealed class ExportAndAppTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("vessel-export-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static Report<OverdueJobsByVesselRow> SampleReport() =>
        new FleetReportService(TestFleet.Build()).OverdueJobsByVessel(TestFleet.AsOf);

    [Fact]
    public async Task Json_export_round_trips_report_rows()
    {
        var path = await new JsonReportExporter().ExportAsync(SampleReport(), _dir);

        await using var stream = File.OpenRead(path);
        var loaded = await JsonSerializer.DeserializeAsync<Report<OverdueJobsByVesselRow>>(stream, JsonReportExporter.Options);
        Assert.NotNull(loaded);
        Assert.Equal("overdue-jobs-by-vessel", loaded.Name);
        Assert.Equal(["J-1", "J-2"], Assert.Single(loaded.Rows).OverdueJobIds);
    }

    [Fact]
    public async Task Csv_export_writes_snake_case_header_and_invariant_values()
    {
        var path = await new CsvReportExporter().ExportAsync(SampleReport(), _dir);

        var lines = await File.ReadAllLinesAsync(path);
        Assert.Equal("imo,vessel_name,vessel_type,overdue_job_count,max_days_overdue,estimated_cost_usd,urgency,overdue_job_ids", lines[0]);
        Assert.Equal("9310006,Test Tanker,Tanker,2,40,54000.00,Critical,J-1;J-2", lines[1]);
    }

    [Fact]
    public async Task Export_service_writes_every_format()
    {
        var service = new ReportExportService(Path.Combine(_dir, "out"), [new JsonReportExporter(), new CsvReportExporter()]);

        var files = await service.ExportAsync(SampleReport());

        Assert.Equal(2, files.Count);
        Assert.All(files, f => Assert.True(File.Exists(f)));
    }

    [Fact]
    public async Task Application_imports_reports_and_exports_eight_files()
    {
        var outDir = Path.Combine(_dir, "app-out");
        var console = new StringWriter();
        var app = new FleetApplication(
            new FleetImporter(),
            fleet => new FleetReportService(fleet),
            dir => new ReportExportService(dir, [new JsonReportExporter(), new CsvReportExporter()]),
            console);

        var exit = await app.RunAsync(new CommandLineOptions(AppCommand.Report, TestFleet.RepoDataDirectory, outDir, TestFleet.AsOf));

        Assert.Equal(0, exit);
        Assert.Equal(8, Directory.GetFiles(outDir).Length);
        Assert.Contains("Rejected 6 invalid row(s)", console.ToString());
    }

    [Fact]
    public void Command_line_parses_options_and_rejects_unknown_arguments()
    {
        var options = CommandLineOptions.Parse(["--data", "d", "--out", "o", "--as-of", "2026-01-31"], TestFleet.AsOf);

        Assert.Equal(new CommandLineOptions(AppCommand.Report, "d", "o", new DateOnly(2026, 1, 31)), options);
        Assert.Equal(AppCommand.GenerateData, CommandLineOptions.Parse(["generate-data"], TestFleet.AsOf).Command);
        Assert.Throws<ArgumentException>(() => CommandLineOptions.Parse(["--as-of", "31/01/2026"], TestFleet.AsOf));
        Assert.Throws<ArgumentException>(() => CommandLineOptions.Parse(["--bogus"], TestFleet.AsOf));
    }
}
