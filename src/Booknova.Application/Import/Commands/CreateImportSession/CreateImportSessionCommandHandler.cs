using System.Text.Json;
using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Import;
using MediatR;

namespace Booknova.Application.Import.Commands.CreateImportSession;

public sealed class CreateImportSessionCommandHandler(
    IImportSessionRepository sessionRepo,
    ICurrentTenantService tenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateImportSessionCommand, Result<ImportSessionDto>>
{
    public async Task<Result<ImportSessionDto>> Handle(
        CreateImportSessionCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return Result.Invalid(new ValidationError("File content cannot be empty"));

        var tenantId = tenantService.GetTenantIdOrThrow();
        var rows = ImportFileParser.Parse(request.FileName, request.Content);

        var errors   = rows.Where(r => !r.IsValid).Select(r => $"Row {r.RowNumber}: {r.Error}").ToList();
        var warnings = new List<string>();

        var session = new ImportSession(tenantId, request.FileName);
        session.SetValidationResult(
            totalRows:    rows.Count,
            invalidRows:  errors.Count,
            warningCount: warnings.Count,
            parsedRowsJson:  JsonSerializer.Serialize(rows),
            errorsJson:      JsonSerializer.Serialize(errors),
            warningsJson:    JsonSerializer.Serialize(warnings));

        await sessionRepo.AddAsync(session, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(ToDto(session, rows, errors, warnings));
    }

    internal static ImportSessionDto ToDto(
        ImportSession session,
        IList<ParsedImportRow>? rows = null,
        IList<string>? errors = null,
        IList<string>? warnings = null)
    {
        rows     ??= JsonSerializer.Deserialize<List<ParsedImportRow>>(session.ParsedRowsJson) ?? [];
        errors   ??= JsonSerializer.Deserialize<List<string>>(session.ErrorsJson)   ?? [];
        warnings ??= JsonSerializer.Deserialize<List<string>>(session.WarningsJson) ?? [];

        return new ImportSessionDto(
            session.Id,
            session.TenantId,
            session.FileName,
            session.TotalRows,
            session.InvalidRows,
            session.WarningCount,
            session.Status,
            session.CreatedAt,
            warnings,
            errors,
            rows.Select(r => new ImportRowDto(
                r.RowNumber, r.ClientName,
                r.Email ?? string.Empty,
                r.Phone ?? string.Empty,
                r.ServiceName ?? string.Empty,
                r.Date ?? string.Empty,
                r.Notes ?? string.Empty)).ToList());
    }
}
