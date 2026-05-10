using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Commands.SetClientPreference;

public sealed class SetClientPreferenceCommandHandler(
    IClientRepository clientRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SetClientPreferenceCommand, Result<ClientPreferenceDto>>
{
    private static readonly HashSet<string> AllowedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "preferred_employee",
        "allergies",
        "favorite_products",
        "preferred_temperature",
        "communication_preference"
    };

    public async Task<Result<ClientPreferenceDto>> Handle(SetClientPreferenceCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Key))
            return Result.Invalid(new ValidationError("Preference key is required"));

        if (string.IsNullOrWhiteSpace(request.Value))
            return Result.Invalid(new ValidationError("Preference value is required"));

        var key = request.Key.Trim().ToLowerInvariant();
        if (!AllowedKeys.Contains(key))
            return Result.Invalid(new ValidationError($"Unsupported preference key: {request.Key}"));

        var client = await clientRepository.GetByIdWithDetailsAsync(request.ClientId, ct);
        if (client is null)
            return Result.NotFound("Client not found");

        client.SetPreference(key, request.Value.Trim());
        clientRepository.Update(client);
        await unitOfWork.SaveChangesAsync(ct);

        var value = client.Preferences.FirstOrDefault(preference => preference.Key == key)?.Value ?? request.Value.Trim();
        return Result.Success(new ClientPreferenceDto(client.Id, key, value));
    }
}
