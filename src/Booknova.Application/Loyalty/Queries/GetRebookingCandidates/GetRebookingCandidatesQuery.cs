using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetRebookingCandidates;

public sealed record GetRebookingCandidatesQuery(int OlderThanDays = 30) : IRequest<Result<IReadOnlyList<RebookingCandidateDto>>>;

public sealed record RebookingCandidateDto(Guid ClientId, string ClientName, DateTime LastVisit);
