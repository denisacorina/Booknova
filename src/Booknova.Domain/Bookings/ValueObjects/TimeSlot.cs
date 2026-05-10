using Booknova.Domain.Services.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Bookings.ValueObjects;

public sealed class TimeSlot : ValueObject
{
    public DateTime Start { get; }
    public DateTime End { get; }

    public TimeSlot(DateTime start, DateTime end)
    {
        if (end <= start) throw new ArgumentException("End must be after start");
        Start = start.ToUniversalTime();
        End = end.ToUniversalTime();
    }

    public Duration Duration => new((int)(End - Start).TotalMinutes);

    public bool Overlaps(TimeSlot other) => Start < other.End && End > other.Start;

    public bool Contains(DateTime point) => point >= Start && point <= End;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Start;
        yield return End;
    }

    public override string ToString() => $"{Start:yyyy-MM-dd HH:mm} – {End:HH:mm} UTC";
}
