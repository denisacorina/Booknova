using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetSalonDiscovery;

public sealed class GetSalonDiscoveryQueryHandler(ISalonDiscoveryRepository discoveryRepo)
    : IRequestHandler<GetSalonDiscoveryQuery, Result<IList<SalonDiscoveryItem>>>
{
    public async Task<Result<IList<SalonDiscoveryItem>>> Handle(GetSalonDiscoveryQuery request, CancellationToken ct)
    {
        var items = await discoveryRepo.GetDiscoveryDataAsync(ct);
        return Result.Success(items);
    }
}
