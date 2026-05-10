using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Services.Commands.SetServiceStatus;

public sealed class SetServiceStatusCommandHandler(
    IRepository<Domain.Services.Service> serviceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SetServiceStatusCommand, Result>
{
    public async Task<Result> Handle(SetServiceStatusCommand request, CancellationToken ct)
    {
        var service = await serviceRepository.GetByIdAsync(request.ServiceId, ct);
        if (service is null) return Result.NotFound("Service not found");

        if (request.IsActive) service.Activate();
        else service.Deactivate();

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
