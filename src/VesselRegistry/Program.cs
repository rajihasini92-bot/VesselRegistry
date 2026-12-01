using VesselRegistry.App;
using VesselRegistry.Domain;
using VesselRegistry.Export;
using VesselRegistry.Import;
using VesselRegistry.Reporting;

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

try
{
    var options = CommandLineOptions.Parse(args, DateOnly.FromDateTime(DateTime.Today));
    var app = new FleetApplication(
        new FleetImporter(),
        fleet => new FleetReportService(fleet),
        outputDir => new ReportExportService(outputDir, [new JsonReportExporter(), new CsvReportExporter()]),
        Console.Out);

    return await app.RunAsync(options, cts.Token);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    Console.Error.WriteLine(CommandLineOptions.Usage);
    return 64;
}
catch (FileNotFoundException ex)
{
    Console.Error.WriteLine($"error: {ex.Message} (run from the repository root or pass --data <dir>)");
    return 66;
}
catch (FleetDataException ex)
{
    Console.Error.WriteLine($"fleet data error: {ex.Message}");
    return 65;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("cancelled");
    return 130;
}
