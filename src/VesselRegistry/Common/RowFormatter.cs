using System.Collections;
using System.Globalization;
using System.Reflection;

namespace VesselRegistry.Common;

/// <summary>Flattens record rows into ordered (column, text) pairs for tabular outputs such as CSV and the console.</summary>
public static class RowFormatter
{
    public static IReadOnlyList<PropertyInfo> Columns<TRow>() =>
        typeof(TRow).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0)
            .OrderBy(p => p.MetadataToken)
            .ToList();

    public static IReadOnlyList<string> Values<TRow>(TRow row, IReadOnlyList<PropertyInfo> columns) =>
        columns.Select(c => Format(c.GetValue(row))).ToList();

    public static string Format(object? value) => value switch
    {
        null => string.Empty,
        string s => s,
        decimal d => d.ToString("0.00", CultureInfo.InvariantCulture),
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        IEnumerable items => string.Join(';', items.Cast<object?>().Select(Format)),
        _ => value.ToString() ?? string.Empty,
    };
}
