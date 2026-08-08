using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetRebookingCandidates;

public sealed class GetRebookingCandidatesQueryHandler(
    ILoyaltyRepository loyaltyRepository)
    : IRequestHandler<GetRebookingCandidatesQuery, Result<IReadOnlyList<RebookingCandidateDto>>>
{
    public async Task<Result<IReadOnlyList<RebookingCandidateDto>>> Handle(GetRebookingCandidatesQuery request, CancellationToken ct)
    {
        var days = Math.Max(1, request.OlderThanDays);
        var items = await loyaltyRepository.GetRebookingCandidatesAsync(days, ct);

        var result = items
            .Select(x => new RebookingCandidateDto(x.ClientId, x.ClientName, x.LastVisit))
            .ToList();

        return Result.Success<IReadOnlyList<RebookingCandidateDto>>(result);
    }
}
