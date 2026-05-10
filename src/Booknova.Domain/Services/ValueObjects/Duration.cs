using Booknova.SharedKernel;

namespace Booknova.Domain.Services.ValueObjects;

public sealed class Duration : ValueObject
{
    public int Minutes { get; }
    public static readonly Duration Zero = new(0);

    public Duration(int minutes)
    {
        if (minutes < 0) throw new ArgumentException("Duration cannot be negative");
        Minutes = minutes;
    }

    public Duration Add(Duration other) => new(Minutes + other.Minutes);
    public TimeSpan ToTimeSpan() => TimeSpan.FromMinutes(Minutes);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Minutes;
    }

    public override string ToString() => Minutes >= 60
        ? $"{Minutes / 60}h {Minutes % 60}min"
        : $"{Minutes}min";
}
