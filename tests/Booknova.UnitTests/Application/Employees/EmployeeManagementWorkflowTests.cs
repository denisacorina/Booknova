using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Employees.Commands.AddEmployeeHoliday;
using Booknova.Application.Employees.Commands.CreateEmployeePromotion;
using Booknova.Application.Employees.Commands.UpdateEmployeePromotion;
using Booknova.Domain.Employees;
using Booknova.Domain.Marketplace;
using Booknova.Domain.Services;
using Booknova.Domain.Services.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using NSubstitute;

namespace Booknova.UnitTests.Application.Employees;

public class EmployeeManagementWorkflowTests
{
    [Fact]
    public async Task AddHoliday_DuplicateDate_ReturnsConflict()
    {
        var employeeRepository = Substitute.For<IEmployeeRepository>();
        var currentTenant = Substitute.For<ICurrentTenantService>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var tenantId = Guid.NewGuid();
        var employee = new Employee(tenantId, Guid.NewGuid(), "Ana", "Pop");
        var date = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(3));
        employee.AddHoliday(date, "Vacation");

        currentTenant.GetTenantIdOrThrow().Returns(tenantId);
        employeeRepository.GetWithScheduleAsync(employee.Id, Arg.Any<CancellationToken>()).Returns(employee);

        var handler = new AddEmployeeHolidayCommandHandler(employeeRepository, currentTenant, unitOfWork);
        var result = await handler.Handle(new AddEmployeeHolidayCommand(employee.Id, date, "Another note"), CancellationToken.None);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreatePromotion_OverlappingActivePromotion_ReturnsConflict()
    {
        var employeeRepo = Substitute.For<IEmployeeRepository>();
        var serviceRepo = Substitute.For<IServiceRepository>();
        var promotionRepo = Substitute.For<IEmployeePromotionRepository>();
        var tenantService = Substitute.For<ICurrentTenantService>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var tenantId = Guid.NewGuid();
        var salonId = Guid.NewGuid();
        var employee = new Employee(tenantId, salonId, "Mia", "Ionescu");
        var service = new Service(tenantId, salonId, Guid.NewGuid(), "Haircut", new Money(40, "EUR"), new Duration(45));

        var startsAt = DateTime.UtcNow.AddDays(1);
        var endsAt = startsAt.AddDays(7);
        var existing = new EmployeeServicePromotion(
            tenantId, employee.Id, service.Id, "Existing", 15, startsAt.AddDays(-1), startsAt.AddDays(2));

        employeeRepo.GetByIdAsync(employee.Id, Arg.Any<CancellationToken>()).Returns(employee);
        serviceRepo.GetByIdAsync(service.Id, Arg.Any<CancellationToken>()).Returns(service);
        promotionRepo.GetByEmployeeAsync(employee.Id, Arg.Any<CancellationToken>()).Returns([existing]);
        tenantService.GetTenantIdOrThrow().Returns(tenantId);

        var handler = new CreateEmployeePromotionCommandHandler(employeeRepo, serviceRepo, promotionRepo, tenantService, unitOfWork);
        var result = await handler.Handle(
            new CreateEmployeePromotionCommand(employee.Id, service.Id, "New promo", 20, startsAt, endsAt),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        await promotionRepo.DidNotReceive().AddAsync(Arg.Any<EmployeeServicePromotion>(), Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdatePromotion_OverlappingActivePromotion_ReturnsConflict()
    {
        var promotionRepo = Substitute.For<IEmployeePromotionRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();

        var tenantId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();

        var target = new EmployeeServicePromotion(
            tenantId, employeeId, serviceId, "Target", 10, DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(3));
        var overlapping = new EmployeeServicePromotion(
            tenantId, employeeId, serviceId, "Overlap", 15, DateTime.UtcNow.AddDays(2), DateTime.UtcNow.AddDays(4));

        promotionRepo.GetByIdAsync(target.Id, Arg.Any<CancellationToken>()).Returns(target);
        promotionRepo.GetByEmployeeAsync(employeeId, Arg.Any<CancellationToken>()).Returns([target, overlapping]);

        var handler = new UpdateEmployeePromotionCommandHandler(promotionRepo, unitOfWork);
        var result = await handler.Handle(
            new UpdateEmployeePromotionCommand(
                employeeId,
                target.Id,
                "Updated title",
                25,
                DateTime.UtcNow.AddDays(2),
                DateTime.UtcNow.AddDays(5),
                true),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        promotionRepo.DidNotReceive().Update(Arg.Any<EmployeeServicePromotion>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}

