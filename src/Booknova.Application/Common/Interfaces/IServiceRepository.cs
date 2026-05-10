namespace Booknova.Application.Common.Interfaces;

public interface IServiceRepository : IRepository<Domain.Services.Service>
{
    Task<IList<Domain.Services.Service>> GetBySalonAsync(Guid salonId, CancellationToken ct = default);
}
