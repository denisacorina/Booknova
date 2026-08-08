using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Import.Commands.ConfirmImport;

public sealed record ConfirmImportCommand(Guid SessionId) : IRequest<Result<ImportConfirmResultDto>>;
