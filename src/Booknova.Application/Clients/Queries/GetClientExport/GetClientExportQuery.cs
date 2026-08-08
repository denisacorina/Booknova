using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClientExport;

public sealed record GetClientExportQuery(Guid ClientId) : IRequest<Result<ClientExportDto>>;

public sealed record ClientExportDto(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    string VipLevel,
    int NoShowCount,
    DateTime CreatedAt);
