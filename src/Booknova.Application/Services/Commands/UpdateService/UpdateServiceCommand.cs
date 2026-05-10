using Ardalis.Result;
using Booknova.Application.Services.Queries.GetServices;
using MediatR;

namespace Booknova.Application.Services.Commands.UpdateService;

public sealed record UpdateServiceCommand(
    Guid ServiceId,
    string Name,
    string Category,
    int DurationMinutes,
    decimal Price,
    string? Description,
    int BufferMinutes) : IRequest<Result<ServiceDto>>;
