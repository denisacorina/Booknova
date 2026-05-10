using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Commands.SetClientPreference;

public sealed record SetClientPreferenceCommand(Guid ClientId, string Key, string Value)
    : IRequest<Result<ClientPreferenceDto>>;

public sealed record ClientPreferenceDto(
    Guid ClientId,
    string Key,
    string Value);
