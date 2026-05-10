using Booknova.Domain.Employees;

namespace Booknova.UnitTests.Domain;

public class EmployeeScheduleTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid SalonId = Guid.NewGuid();
    private static readonly Guid LocationId = Guid.NewGuid();

    private static Employee MakeEmployee() =>
        new(TenantId, SalonId, "Jane", "Stylist");

    [Fact]
    public void SetSchedule_NewDay_AddsSchedule()
    {
        var employee = MakeEmployee();

        employee.SetSchedule(LocationId, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0));

        var schedule = Assert.Single(employee.Schedules);
        Assert.Equal(DayOfWeek.Monday, schedule.Day);
        Assert.Equal(new TimeOnly(9, 0), schedule.StartsAt);
        Assert.Equal(new TimeOnly(17, 0), schedule.EndsAt);
    }

    [Fact]
    public void SetSchedule_SameLocationAndDay_ReplacesSchedule()
    {
        var employee = MakeEmployee();

        employee.SetSchedule(LocationId, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0));
        employee.SetSchedule(LocationId, DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(16, 0));

        var schedule = Assert.Single(employee.Schedules);
        Assert.Equal(new TimeOnly(10, 0), schedule.StartsAt);
        Assert.Equal(new TimeOnly(16, 0), schedule.EndsAt);
    }

    [Fact]
    public void ClearSchedule_ExistingDay_RemovesSchedule()
    {
        var employee = MakeEmployee();
        employee.SetSchedule(LocationId, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0));

        employee.ClearSchedule(LocationId, DayOfWeek.Monday);

        Assert.Empty(employee.Schedules);
    }
}
