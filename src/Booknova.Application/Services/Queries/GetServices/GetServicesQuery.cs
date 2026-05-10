using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Services.Queries.GetServices;

public sealed record GetServicesQuery(Guid SalonId) : IRequest<Result<IList<ServiceDto>>>;

public sealed record ServiceDto(
    Guid Id,
    string Name,
    string Category,
    int DurationMinutes,
    decimal Price,
    bool IsActive);
