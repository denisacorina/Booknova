namespace Booknova.Application.Import;

public sealed record ImportSessionDto(
    Guid Id,
    Guid TenantId,
    string FileName,
    int TotalRows,
    int InvalidRows,
    int WarningCount,
    string Status,
    DateTime CreatedAt,
    IList<string> Warnings,
    IList<string> Errors,
    IList<ImportRowDto> Rows);

public sealed record ImportRowDto(
    int RowNumber,
    string ClientName,
    string Email,
    string Phone,
    string ServiceName,
    string Date,
    string Notes);

public sealed record ImportConfirmResultDto(
    Guid SessionId,
    int ImportedRows,
    int SkippedRows,
    DateTime ImportedAt);

public sealed record ParsedImportRow(
    int RowNumber,
    string ClientName,
    string? Email,
    string? Phone,
    string? ServiceName,
    string? Date,
    string? Notes,
    bool IsValid,
    string? Error);
