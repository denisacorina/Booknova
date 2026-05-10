using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClientDetails;

public sealed record GetClientDetailsQuery(Guid ClientId) : IRequest<Result<ClientDetailsDto>>;

public sealed record ClientDetailsDto(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    string VipLevel,
    int NoShowCount,
    bool IsBlacklisted,
    string? BlacklistReason,
    DateOnly? DateOfBirth,
    IList<ClientNoteDto> Notes,
    IList<ClientPreferenceDto> Preferences);

public sealed record ClientNoteDto(
    Guid Id,
    Guid AuthorId,
    string Content,
    DateTime CreatedAt);

public sealed record ClientPreferenceDto(
    string Key,
    string Value);
