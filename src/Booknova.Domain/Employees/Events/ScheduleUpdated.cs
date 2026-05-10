using Booknova.SharedKernel;

namespace Booknova.Domain.Employees.Events;

public sealed record ScheduleUpdated(Guid EmployeeId, Guid TenantId) : DomainEvent;
