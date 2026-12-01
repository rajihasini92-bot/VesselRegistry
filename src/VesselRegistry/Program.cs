using System.Globalization;
using VesselRegistry.DataGeneration;
using VesselRegistry.Domain;
using VesselRegistry.Import;

var dataDir = args.Length > 1 ? args[1] : "data";
var asOf = DateOnly.FromDateTime(DateTime.Today);

if (args.FirstOrDefault() == "generate-data")
{
    var counts = await new SyntheticFleetGenerator(asOf).WriteAsync(dataDir);
    Console.WriteLine($"Wrote {counts} rows to {dataDir}");
    return 0;
}

var fleet = new Fleet();
var summary = await new FleetImporter().ImportAsync(dataDir, fleet);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"Imported {summary.VesselsImported} vessels, {summary.EquipmentImported} equipment, {summary.JobsImported} jobs"));
foreach (var issue in summary.Issues) Console.WriteLine($"  rejected {issue}");
return 0;
