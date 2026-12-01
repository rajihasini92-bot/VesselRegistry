using VesselRegistry.Common;
using VesselRegistry.Domain;
using VesselRegistry.Import;

namespace VesselRegistry.Tests;

public sealed class ImportTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("vessel-import-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public async Task Committed_sample_data_imports_expected_counts_and_reports_bad_rows()
    {
        var fleet = new Fleet();

        var summary = await new FleetImporter().ImportAsync(TestFleet.RepoDataDirectory, fleet);

        Assert.Equal(15, summary.VesselsImported);
        Assert.Equal(60, summary.EquipmentImported);
        Assert.Equal(60, summary.JobsImported);
        Assert.Equal(6, summary.RejectedRows);
        Assert.Contains(summary.Issues, i => i is { File: "vessels.csv", Field: "imo" });
        Assert.Contains(summary.Issues, i => i.Reason.Contains("duplicate id 'MJ-0001'"));
        Assert.Contains(fleet.Vessels.GetAll(), v => v is Tanker);
        Assert.Contains(fleet.Vessels.GetAll(), v => v is BulkCarrier);
    }

    [Fact]
    public async Task Invalid_rows_are_collected_without_aborting_the_import()
    {
        await WriteFleetAsync(
            vessels: """
                9310006,Good,Tanker,VLCC,Panama,2015,300000,2024-01-01,350000,
                9310007,BadImo,Tanker,VLCC,Panama,2015,300000,2024-01-01,350000,
                9322372,BadType,Submarine,X,Malta,2012,80000,2024-01-01,,7
                9334741,BadYear,BulkCarrier,Panamax,Malta,abc,80000,2024-01-01,,7
                """,
            equipment: "EQ-1,9310006,Main engine,MainEngine,MAN,2015-01-01\nEQ-2,9310006,Mystery,Teleporter,Acme,2015-01-01",
            jobs: "J-1,9310006,EQ-1,Overhaul,High,2026-01-01,,1000\nJ-2,9310006,EQ-1,Overhaul,Urgentish,2026-01-01,,1000");

        var fleet = new Fleet();
        var summary = await new FleetImporter().ImportAsync(_dir, fleet);

        Assert.Equal((1, 1, 1), (summary.VesselsImported, summary.EquipmentImported, summary.JobsImported));
        Assert.Collection(summary.Issues,
            i => Assert.Equal(("imo", 3), (i.Field, i.LineNumber)),
            i => Assert.Equal("type", i.Field),
            i => Assert.Equal("year_built", i.Field),
            i => Assert.Equal("category", i.Field),
            i => Assert.Equal("priority", i.Field));
    }

    [Fact]
    public async Task Job_for_equipment_on_another_vessel_is_rejected()
    {
        await WriteFleetAsync(
            vessels: "9310006,A,Tanker,MR,Panama,2015,50000,2024-01-01,58000,\n9322372,B,BulkCarrier,Supramax,Malta,2012,56000,2024-01-01,,5",
            equipment: "EQ-1,9310006,Main engine,MainEngine,MAN,2015-01-01",
            jobs: "J-1,9322372,EQ-1,Overhaul,High,2026-01-01,,1000");

        var summary = await new FleetImporter().ImportAsync(_dir, new Fleet());

        var issue = Assert.Single(summary.Issues);
        Assert.Equal("equipment_id", issue.Field);
        Assert.Contains("belongs to vessel 9310006", issue.Reason);
    }

    [Fact]
    public async Task Missing_required_header_column_throws_CsvValidationException()
    {
        var path = Path.Combine(_dir, "broken.csv");
        await File.WriteAllTextAsync(path, "imo,name\n9310006,X\n");

        var ex = await Assert.ThrowsAsync<CsvValidationException>(async () =>
        {
            await foreach (var _ in new CsvFileReader().ReadAsync(path, new VesselCsvMapper().RequiredColumns)) { }
        });
        Assert.Equal(1, ex.LineNumber);
        Assert.Contains("type", ex.Field);
    }

    [Fact]
    public async Task Reader_streams_rows_with_line_numbers_and_skips_blank_lines()
    {
        var path = Path.Combine(_dir, "rows.csv");
        await File.WriteAllTextAsync(path, "a,b\n1,\"x, y\"\n\n2,\"say \"\"hi\"\"\"\n");

        var rows = new List<CsvRow>();
        await foreach (var row in new CsvFileReader().ReadAsync(path, ["a", "b"]))
            rows.Add(row);

        Assert.Equal([2, 4], rows.Select(r => r.LineNumber));
        Assert.Equal("x, y", rows[0].Required("b"));
        Assert.Equal("say \"hi\"", rows[1].Required("b"));
    }

    [Theory]
    [InlineData("9310006", true)]
    [InlineData("9074729", true)]
    [InlineData("9999999", false)]
    [InlineData("931000", false)]
    [InlineData("93100A6", false)]
    public void Imo_check_digit_is_validated(string imo, bool valid) => Assert.Equal(valid, ImoNumber.IsValid(imo));

    [Fact]
    public void CsvText_round_trips_special_characters()
    {
        var line = CsvText.JoinLine(["plain", "with,comma", "with \"quote\""]);

        Assert.Equal(["plain", "with,comma", "with \"quote\""], CsvText.SplitLine(line));
    }

    private async Task WriteFleetAsync(string vessels, string equipment, string jobs)
    {
        await File.WriteAllTextAsync(Path.Combine(_dir, FleetImporter.VesselsFile),
            "imo,name,type,class,flag,year_built,dwt,last_dry_dock,cargo_tank_capacity_m3,hold_count\n" + vessels);
        await File.WriteAllTextAsync(Path.Combine(_dir, FleetImporter.EquipmentFile),
            "equipment_id,vessel_imo,name,category,maker,installed_on\n" + equipment);
        await File.WriteAllTextAsync(Path.Combine(_dir, FleetImporter.JobsFile),
            "job_id,vessel_imo,equipment_id,description,priority,due_date,completed_on,cost_usd\n" + jobs);
    }
}
