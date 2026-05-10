using Booknova.SharedKernel;

namespace Booknova.Domain.Employees.Events;

public sealed record EmployeeAdded(
    Guid EmployeeId, Guid TenantId, Guid SalonId,
    string FirstName, string LastName) : DomainEvent;
