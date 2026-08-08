using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Reports.Queries.GetRevenueReport;

public sealed record GetRevenueReportQuery(DateOnly From, DateOnly To)
    : IRequest<Result<RevenueReportDto>>;
