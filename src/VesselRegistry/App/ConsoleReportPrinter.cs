using VesselRegistry.Common;
using VesselRegistry.Reporting;

namespace VesselRegistry.App;

public sealed class ConsoleReportPrinter(TextWriter output)
{
    private const int MaxCellWidth = 34;

    public void Print<TRow>(Report<TRow> report)
    {
        output.WriteLine();
        output.WriteLine($"== {report.Title} (as of {report.AsOf:yyyy-MM-dd}) — {report.Rows.Count} row(s)");
        if (report.Rows.Count == 0)
        {
            output.WriteLine("   (none)");
            return;
        }

        var columns = RowFormatter.Columns<TRow>();
        var headers = columns.Select(c => c.Name).ToList();
        var cells = report.Rows.Select(r => RowFormatter.Values(r, columns).Select(Truncate).ToList()).ToList();
        var widths = headers.Select((h, i) => Math.Max(h.Length, cells.Max(row => row[i].Length))).ToList();

        output.WriteLine("   " + string.Join("  ", headers.Select((h, i) => h.PadRight(widths[i]))));
        output.WriteLine("   " + string.Join("  ", widths.Select(w => new string('-', w))));
        foreach (var row in cells)
            output.WriteLine("   " + string.Join("  ", row.Select((v, i) => v.PadRight(widths[i]))));
    }

    private static string Truncate(string value) => value.Length <= MaxCellWidth ? value : value[..(MaxCellWidth - 1)] + "…";
}
