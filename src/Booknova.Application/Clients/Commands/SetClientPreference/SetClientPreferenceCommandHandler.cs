using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Commands.SetClientPreference;

public sealed class SetClientPreferenceCommandHandler(
    IClientRepository clientRepository,
    ICurrentTenantService tenantService,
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

        var tenantId = tenantService.GetTenantIdOrThrow();
        var client = await clientRepository.GetByIdWithDetailsAsync(request.ClientId, ct);
        if (client is null || client.TenantId != tenantId)
            return Result.NotFound("Client not found");

        var existing = client.Preferences.FirstOrDefault(preference => preference.Key == key);
        var preference = client.SetPreference(key, request.Value.Trim());
        if (existing is null)
            clientRepository.AddPreference(preference);

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new ClientPreferenceDto(client.Id, key, preference.Value));
    }
}
