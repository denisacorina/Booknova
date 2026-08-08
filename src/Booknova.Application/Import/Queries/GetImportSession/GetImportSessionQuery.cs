using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Import.Queries.GetImportSession;

public sealed record GetImportSessionQuery(Guid SessionId) : IRequest<Result<ImportSessionDto>>;
