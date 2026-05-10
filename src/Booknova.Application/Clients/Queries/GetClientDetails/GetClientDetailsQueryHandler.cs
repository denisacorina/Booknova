using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClientDetails;

public sealed class GetClientDetailsQueryHandler(IClientRepository clientRepository)
    : IRequestHandler<GetClientDetailsQuery, Result<ClientDetailsDto>>
{
    public async Task<Result<ClientDetailsDto>> Handle(GetClientDetailsQuery request, CancellationToken ct)
    {
        var client = await clientRepository.GetByIdWithDetailsAsync(request.ClientId, ct);
        if (client is null)
            return Result.NotFound("Client not found");

        var notes = client.Notes
            .OrderByDescending(note => note.CreatedAt)
            .Select(note => new ClientNoteDto(
                note.Id,
                note.AuthorId,
                note.Content,
                note.CreatedAt))
            .ToList();

        var preferences = client.Preferences
            .OrderBy(preference => preference.Key)
            .Select(preference => new ClientPreferenceDto(
                preference.Key,
                preference.Value))
            .ToList();

        return Result.Success(new ClientDetailsDto(
            client.Id,
            client.FullName,
            client.Email?.Value,
            client.Phone?.Value,
            client.VipLevel.ToString(),
            client.NoShowCount,
            client.IsBlacklisted,
            client.BlacklistReason,
            client.DateOfBirth,
            notes,
            preferences));
    }
}
