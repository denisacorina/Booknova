using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Commands.AddClientNote;

public sealed record AddClientNoteCommand(Guid ClientId, string Content) : IRequest<Result<ClientNoteDto>>;

public sealed record ClientNoteDto(
    Guid Id,
    Guid ClientId,
    Guid AuthorId,
    string Content,
    DateTime CreatedAt);
