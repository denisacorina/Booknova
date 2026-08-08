using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Reports.Queries.GetClientRetentionReport;

public sealed record GetClientRetentionReportQuery() : IRequest<Result<ClientRetentionReportDto>>;
