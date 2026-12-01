using System.Globalization;
using VesselRegistry.Domain;

namespace VesselRegistry.Import;

/// <summary>One data line of a CSV file, keyed by header name, with typed accessors that raise <see cref="CsvValidationException"/>.</summary>
public sealed record CsvRow(string File, int LineNumber, IReadOnlyDictionary<string, string> Fields)
{
    public string Required(string field)
    {
        var value = Optional(field);
        return value ?? throw Invalid(field, "value is required");
    }

    public string? Optional(string field) =>
        Fields.TryGetValue(field, out var raw) && !string.IsNullOrWhiteSpace(raw) ? raw.Trim() : null;

    public int RequiredInt(string field, int min = int.MinValue, int max = int.MaxValue)
    {
        var raw = Required(field);
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw Invalid(field, $"'{raw}' is not a whole number");
        if (value < min || value > max)
            throw Invalid(field, $"{value} is outside the allowed range {min}..{max}");
        return value;
    }

    public decimal RequiredDecimal(string field, decimal min = decimal.MinValue)
    {
        var raw = Required(field);
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            throw Invalid(field, $"'{raw}' is not a number");
        if (value < min)
            throw Invalid(field, $"{value} must be at least {min}");
        return value;
    }

    public DateOnly RequiredDate(string field) => ParseDate(field, Required(field));

    public DateOnly? OptionalDate(string field) => Optional(field) is { } raw ? ParseDate(field, raw) : null;

    public TEnum RequiredEnum<TEnum>(string field) where TEnum : struct, Enum
    {
        var raw = Required(field);
        return Enum.TryParse<TEnum>(raw.Replace("_", "").Replace(" ", ""), ignoreCase: true, out var value) && Enum.IsDefined(value)
            ? value
            : throw Invalid(field, $"'{raw}' is not one of: {string.Join(", ", Enum.GetNames<TEnum>())}");
    }

    public CsvValidationException Invalid(string field, string reason) => new(File, LineNumber, field, reason);

    private DateOnly ParseDate(string field, string raw) =>
        DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw Invalid(field, $"'{raw}' is not a valid yyyy-MM-dd date");
}
