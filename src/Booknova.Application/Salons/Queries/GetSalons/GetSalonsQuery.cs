using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Salons.Queries.GetSalons;

public sealed record GetSalonsQuery : IRequest<Result<IList<SalonDto>>>;

public sealed record SalonDto(Guid Id, string Name, Guid? MainLocationId);
