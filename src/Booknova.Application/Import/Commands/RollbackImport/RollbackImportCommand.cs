using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Import.Commands.RollbackImport;

public sealed record RollbackImportCommand(Guid SessionId) : IRequest<Result>;
