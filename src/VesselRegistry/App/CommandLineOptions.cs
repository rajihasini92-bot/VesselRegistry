using System.Globalization;

namespace VesselRegistry.App;

public enum AppCommand
{
    Report,
    GenerateData,
    Help,
}

public sealed record CommandLineOptions(AppCommand Command, string DataDirectory, string OutputDirectory, DateOnly AsOf)
{
    public const string Usage = """
        Usage: VesselRegistry [report|generate-data|help] [--data <dir>] [--out <dir>] [--as-of yyyy-MM-dd]

          report         Import data/*.csv, print the four fleet reports and export them to JSON + CSV (default)
          generate-data  Regenerate the synthetic fleet CSVs relative to --as-of
          --data         Directory holding vessels.csv, equipment.csv, maintenance_jobs.csv (default: data)
          --out          Directory for exported reports (default: output)
          --as-of        Reporting date (default: today)
        """;

    /// <exception cref="ArgumentException">Unknown command/option or malformed value.</exception>
    public static CommandLineOptions Parse(IReadOnlyList<string> args, DateOnly today)
    {
        var command = AppCommand.Report;
        string data = "data", output = "output";
        var asOf = today;

        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "report": command = AppCommand.Report; break;
                case "generate-data": command = AppCommand.GenerateData; break;
                case "help" or "-h" or "--help": command = AppCommand.Help; break;
                case "--data": data = ValueAfter(args, ref i); break;
                case "--out": output = ValueAfter(args, ref i); break;
                case "--as-of":
                    var raw = ValueAfter(args, ref i);
                    if (!DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out asOf))
                        throw new ArgumentException($"--as-of expects yyyy-MM-dd, got '{raw}'.");
                    break;
                default: throw new ArgumentException($"Unknown argument '{args[i]}'.");
            }
        }

        return new CommandLineOptions(command, data, output, asOf);
    }

    private static string ValueAfter(IReadOnlyList<string> args, ref int i) =>
        ++i < args.Count ? args[i] : throw new ArgumentException($"{args[i - 1]} requires a value.");
}
