using Booknova.Domain.Packages;

namespace Booknova.Application.Common.Interfaces;

public interface IClientPackageRepository : IRepository<ClientPackage>
{
    Task<ClientPackage?> GetWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<IList<ClientPackage>> GetByClientAsync(Guid clientId, CancellationToken ct = default);
}

