using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Services.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;

namespace Booknova.UnitTests.Domain;

public class MoneyTests
{
    [Fact]
    public void Money_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Money(-1, "EUR"));
    }

    [Fact]
    public void Money_EmptyCurrency_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Money(10, ""));
    }

    [Fact]
    public void Money_NormalizesCurrencyToUpperCase()
    {
        var m = new Money(10, "eur");
        Assert.Equal("EUR", m.Currency);
    }

    [Fact]
    public void Money_ZeroIsValid()
    {
        var m = new Money(0, "EUR");
        Assert.Equal(0, m.Amount);
    }

    [Fact]
    public void Money_Add_SameCurrency_Succeeds()
    {
        var a   = new Money(30, "EUR");
        var b   = new Money(20, "EUR");
        var sum = a.Add(b);
        Assert.Equal(50, sum.Amount);
        Assert.Equal("EUR", sum.Currency);
    }

    [Fact]
    public void Money_Add_DifferentCurrency_Throws()
    {
        var a = new Money(30, "EUR");
        var b = new Money(20, "USD");
        Assert.Throws<InvalidOperationException>(() => a.Add(b));
    }

    [Fact]
    public void Money_Subtract_ResultNegative_Throws()
    {
        var a = new Money(10, "EUR");
        var b = new Money(20, "EUR");
        Assert.Throws<ArgumentException>(() => a.Subtract(b));
    }

    [Fact]
    public void Money_Multiply_ScalesAmount()
    {
        var m      = new Money(50, "EUR");
        var result = m.Multiply(3);
        Assert.Equal(150, result.Amount);
    }

    [Fact]
    public void Money_EqualityByValue()
    {
        var a = new Money(100, "EUR");
        var b = new Money(100, "EUR");
        Assert.Equal(a, b);
    }

    [Fact]
    public void Money_ToString_IncludesAmountAndCurrency()
    {
        var m = new Money(55, "EUR");
        Assert.Contains("55", m.ToString());
        Assert.Contains("EUR", m.ToString());
    }
}

public class DurationTests
{
    [Fact]
    public void Duration_Negative_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Duration(-1));
    }

    [Fact]
    public void Duration_Zero_IsValid()
    {
        var d = new Duration(0);
        Assert.Equal(0, d.Minutes);
    }

    [Fact]
    public void Duration_Add_SumsMinutes()
    {
        var a   = new Duration(30);
        var b   = new Duration(45);
        var sum = a.Add(b);
        Assert.Equal(75, sum.Minutes);
    }

    [Fact]
    public void Duration_ToTimeSpan_MatchesMinutes()
    {
        var d = new Duration(90);
        Assert.Equal(TimeSpan.FromMinutes(90), d.ToTimeSpan());
    }

    [Fact]
    public void Duration_ToString_UnderHour_ShowsMinutes()
    {
        Assert.Equal("45min", new Duration(45).ToString());
    }

    [Fact]
    public void Duration_ToString_OverHour_ShowsHoursAndMin()
    {
        Assert.Equal("1h 30min", new Duration(90).ToString());
    }
}

public class EmailTests
{
    [Fact]
    public void Email_ValidAddress_Succeeds()
    {
        var e = new Email("User@Example.COM");
        Assert.Equal("user@example.com", e.Value);
    }

    [Fact]
    public void Email_WithoutAtSign_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Email("notanemail"));
    }

    [Fact]
    public void Email_Empty_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Email(""));
    }

    [Fact]
    public void Email_NormalizesToLowerAndTrimmed()
    {
        var e = new Email("  Jane@EXAMPLE.com  ");
        Assert.Equal("jane@example.com", e.Value);
    }

    [Fact]
    public void Email_ImplicitStringConversion_Works()
    {
        var e = new Email("a@b.com");
        string s = e;
        Assert.Equal("a@b.com", s);
    }
}

public class TimeSlotTests
{
    private static readonly DateTime Base = new(2025, 6, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TimeSlot_EndBeforeStart_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TimeSlot(Base.AddHours(1), Base));
    }

    [Fact]
    public void TimeSlot_EndEqualsStart_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TimeSlot(Base, Base));
    }

    [Fact]
    public void TimeSlot_Duration_ReflectsMinutes()
    {
        var slot = new TimeSlot(Base, Base.AddMinutes(45));
        Assert.Equal(45, slot.Duration.Minutes);
    }

    [Fact]
    public void TimeSlot_Overlaps_TrueWhenPartiallyOverlapping()
    {
        var a = new TimeSlot(Base, Base.AddHours(2));
        var b = new TimeSlot(Base.AddHours(1), Base.AddHours(3));
        Assert.True(a.Overlaps(b));
    }

    [Fact]
    public void TimeSlot_Overlaps_FalseWhenAdjacent()
    {
        var a = new TimeSlot(Base, Base.AddHours(1));
        var b = new TimeSlot(Base.AddHours(1), Base.AddHours(2));
        Assert.False(a.Overlaps(b));
    }

    [Fact]
    public void TimeSlot_Overlaps_FalseWhenSeparate()
    {
        var a = new TimeSlot(Base, Base.AddHours(1));
        var b = new TimeSlot(Base.AddHours(2), Base.AddHours(3));
        Assert.False(a.Overlaps(b));
    }

    [Fact]
    public void TimeSlot_Contains_TrueForPointInside()
    {
        var slot = new TimeSlot(Base, Base.AddHours(2));
        Assert.True(slot.Contains(Base.AddHours(1)));
    }

    [Fact]
    public void TimeSlot_Contains_FalseForPointOutside()
    {
        var slot = new TimeSlot(Base, Base.AddHours(2));
        Assert.False(slot.Contains(Base.AddHours(3)));
    }

    [Fact]
    public void TimeSlot_EqualityByValue()
    {
        var a = new TimeSlot(Base, Base.AddHours(1));
        var b = new TimeSlot(Base, Base.AddHours(1));
        Assert.Equal(a, b);
    }
}
