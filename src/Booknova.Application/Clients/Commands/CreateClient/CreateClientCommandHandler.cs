using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Clients;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Clients.Commands.CreateClient;

public sealed class CreateClientCommandHandler(
    IClientRepository clientRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateClientCommand, Result<ClientDto>>
{
    public async Task<Result<ClientDto>> Handle(CreateClientCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var email = CreateEmail(request.Email);

        if (email is not null && await clientRepository.GetByEmailAsync(email.Value, ct) is not null)
            return Result.Conflict("A client with this email already exists");

        var phone = CreatePhone(request.Phone);
        var client = new Client(
            tenantId,
            request.FirstName.Trim(),
            request.LastName.Trim(),
            email,
            phone);

        await clientRepository.AddAsync(client, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new ClientDto(
            client.Id,
            client.FullName,
            client.Email?.Value,
            client.Phone?.Value));
    }

    private static Email? CreateEmail(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new Email(value.Trim());

    private static PhoneNumber? CreatePhone(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new PhoneNumber(value.Trim());
}
