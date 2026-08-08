using Booknova.SharedKernel;

namespace Booknova.Domain.Import;

public class ImportSession : TenantAggregateRoot
{
    public string FileName { get; private set; } = string.Empty;
    public string Status { get; private set; } = ImportSessionStatus.Pending;
    public int TotalRows { get; private set; }
    public int InvalidRows { get; private set; }
    public int WarningCount { get; private set; }
    public int ImportedRows { get; private set; }
    public int SkippedRows { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }

    // Stored as JSON in the database
    public string ErrorsJson { get; private set; } = "[]";
    public string WarningsJson { get; private set; } = "[]";
    public string ParsedRowsJson { get; private set; } = "[]";
    public string ImportedClientIdsJson { get; private set; } = "[]";

    protected ImportSession() { }

    public ImportSession(Guid tenantId, string fileName) : base(tenantId)
    {
        FileName = string.IsNullOrWhiteSpace(fileName) ? "import.csv" : fileName.Trim();
    }

    public void SetValidationResult(
        int totalRows, int invalidRows, int warningCount,
        string parsedRowsJson, string errorsJson, string warningsJson)
    {
        TotalRows = totalRows;
        InvalidRows = invalidRows;
        WarningCount = warningCount;
        ParsedRowsJson = parsedRowsJson;
        ErrorsJson = errorsJson;
        WarningsJson = warningsJson;
        Status = invalidRows == totalRows && totalRows > 0
            ? ImportSessionStatus.Failed
            : ImportSessionStatus.Validated;
        SetUpdatedAt();
    }

    public void MarkImported(int importedRows, int skippedRows, string importedClientIdsJson)
    {
        ImportedRows = importedRows;
        SkippedRows = skippedRows;
        ImportedClientIdsJson = importedClientIdsJson;
        Status = ImportSessionStatus.Imported;
        ConfirmedAt = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void MarkRolledBack()
    {
        Status = ImportSessionStatus.RolledBack;
        SetUpdatedAt();
    }
}

public static class ImportSessionStatus
{
    public const string Pending = "Pending";
    public const string Validated = "Validated";
    public const string Failed = "Failed";
    public const string Imported = "Imported";
    public const string RolledBack = "RolledBack";
}
