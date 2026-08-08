using Booknova.Domain.Services;

namespace Booknova.Application.Common.Interfaces;

public interface IEmployeeServiceOfferRepository : IRepository<EmployeeServiceOffer>
{
    Task<IList<EmployeeServiceOffer>> GetOffersForSalonAsync(Guid salonId, Guid? serviceId = null, CancellationToken ct = default);
    Task<IList<Domain.Salons.Salon>> GetSalonsWithServiceAsync(Guid serviceId, CancellationToken ct = default);
}
