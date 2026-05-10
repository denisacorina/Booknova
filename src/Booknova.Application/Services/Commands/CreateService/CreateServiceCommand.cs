using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Services.Commands.CreateService;

public sealed record CreateServiceCommand(
    Guid SalonId,
    string Name,
    string Category,
    int DurationMinutes,
    decimal Price,
    string? Description,
    int BufferMinutes) : IRequest<Result<ServiceDto>>;

public sealed record ServiceDto(
    Guid Id,
    string Name,
    string Category,
    int DurationMinutes,
    decimal Price,
    bool IsActive);
