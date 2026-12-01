namespace VesselRegistry.Domain;

/// <summary>Base type for all expected, user-reportable fleet data failures.</summary>
public abstract class FleetDataException : Exception
{
    protected FleetDataException(string message, Exception? inner = null) : base(message, inner) { }
}

public sealed class CsvValidationException : FleetDataException
{
    public CsvValidationException(string file, int lineNumber, string field, string reason)
        : base($"{file} line {lineNumber}, field '{field}': {reason}")
    {
        File = file;
        LineNumber = lineNumber;
        Field = field;
        Reason = reason;
    }

    public string File { get; }
    public int LineNumber { get; }
    public string Field { get; }
    public string Reason { get; }
}

public sealed class EntityNotFoundException : FleetDataException
{
    public EntityNotFoundException(string entityType, string id)
        : base($"{entityType} with id '{id}' was not found.")
    {
        EntityType = entityType;
        EntityId = id;
    }

    public string EntityType { get; }
    public string EntityId { get; }
}

public sealed class DuplicateEntityException : FleetDataException
{
    public DuplicateEntityException(string entityType, string id)
        : base($"{entityType} with id '{id}' already exists.")
    {
        EntityType = entityType;
        EntityId = id;
    }

    public string EntityType { get; }
    public string EntityId { get; }
}

public sealed class ReportExportException : FleetDataException
{
    public ReportExportException(string reportName, string format, Exception inner)
        : base($"Failed to export report '{reportName}' as {format}: {inner.Message}", inner) { }
}
