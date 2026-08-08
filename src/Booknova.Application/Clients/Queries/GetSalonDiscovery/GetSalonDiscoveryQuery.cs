using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetSalonDiscovery;

public sealed record GetSalonDiscoveryQuery : IRequest<Result<IList<SalonDiscoveryItem>>>;
