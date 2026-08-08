using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Commands.AddClientNote;

public sealed class AddClientNoteCommandHandler(
    IClientRepository clientRepository,
    ICurrentUserService currentUser,
    ICurrentTenantService tenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<AddClientNoteCommand, Result<ClientNoteDto>>
{
    public async Task<Result<ClientNoteDto>> Handle(AddClientNoteCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return Result.Invalid(new ValidationError("Note content is required"));

        var tenantId = tenantService.GetTenantIdOrThrow();
        var client = await clientRepository.GetByIdAsync(request.ClientId, ct);
        if (client is null || client.TenantId != tenantId)
            return Result.NotFound("Client not found");

        var note = client.AddNote(currentUser.GetUserIdOrThrow(), request.Content.Trim());
        clientRepository.AddNote(note);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new ClientNoteDto(
            note.Id,
            note.ClientId,
            note.AuthorId,
            note.Content,
            note.CreatedAt));
    }
}
