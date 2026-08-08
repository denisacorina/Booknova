using System.Text.Json;
using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Clients;
using Booknova.Domain.Import;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Import.Commands.ConfirmImport;

public sealed class ConfirmImportCommandHandler(
    IImportSessionRepository sessionRepo,
    IClientRepository clientRepo,
    ICurrentTenantService tenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ConfirmImportCommand, Result<ImportConfirmResultDto>>
{
    public async Task<Result<ImportConfirmResultDto>> Handle(
        ConfirmImportCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.GetTenantIdOrThrow();
        var session  = await sessionRepo.GetByTenantAsync(request.SessionId, tenantId, ct);

        if (session is null)
            return Result.NotFound("Import session not found");

        if (session.Status != ImportSessionStatus.Validated)
            return Result.Conflict($"Session cannot be confirmed in status '{session.Status}'");

        var rows = JsonSerializer.Deserialize<List<ParsedImportRow>>(session.ParsedRowsJson) ?? [];
        var validRows = rows.Where(r => r.IsValid).ToList();

        var importedClientIds = new List<Guid>();
        int imported = 0, skipped = 0;

        foreach (var row in validRows)
        {
            // Deduplicate by email within the tenant
            if (!string.IsNullOrWhiteSpace(row.Email))
            {
                var existing = await clientRepo.GetByEmailAsync(row.Email, ct);
                if (existing is not null) { skipped++; continue; }
            }

            var nameParts = row.ClientName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            var firstName = nameParts[0];
            var lastName  = nameParts.Length > 1 ? nameParts[1] : string.Empty;

            Email? email = null;
            if (!string.IsNullOrWhiteSpace(row.Email))
                try { email = new Email(row.Email); } catch { skipped++; continue; }

            PhoneNumber? phone = null;
            if (!string.IsNullOrWhiteSpace(row.Phone))
                try { phone = new PhoneNumber(row.Phone); } catch { /* phone ignored if invalid */ }

            var client = new Client(tenantId, firstName, lastName, email, phone);

            // Attach service/date/notes as a client note for historical context
            if (!string.IsNullOrWhiteSpace(row.ServiceName) || !string.IsNullOrWhiteSpace(row.Date))
            {
                var noteText = BuildHistoryNote(row);
                client.AddNote(Guid.Empty, noteText);
            }

            await clientRepo.AddAsync(client, ct);
            importedClientIds.Add(client.Id);
            imported++;
        }

        session.MarkImported(imported, skipped, JsonSerializer.Serialize(importedClientIds));
        sessionRepo.Update(session);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new ImportConfirmResultDto(
            session.Id, imported, skipped, session.ConfirmedAt!.Value));
    }

    private static string BuildHistoryNote(ParsedImportRow row)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(row.ServiceName)) parts.Add($"Service: {row.ServiceName}");
        if (!string.IsNullOrWhiteSpace(row.Date))        parts.Add($"Date: {row.Date}");
        if (!string.IsNullOrWhiteSpace(row.Notes))       parts.Add(row.Notes);
        return "[Imported] " + string.Join(" | ", parts);
    }
}
