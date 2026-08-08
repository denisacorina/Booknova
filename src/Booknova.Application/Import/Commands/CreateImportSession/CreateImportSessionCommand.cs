using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Import.Commands.CreateImportSession;

public sealed record CreateImportSessionCommand(string FileName, string Content)
    : IRequest<Result<ImportSessionDto>>;
