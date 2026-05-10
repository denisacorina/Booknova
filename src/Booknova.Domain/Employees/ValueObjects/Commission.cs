using Booknova.SharedKernel;

namespace Booknova.Domain.Employees.ValueObjects;

public sealed class Commission : ValueObject
{
    public decimal Percentage { get; }
    public static readonly Commission Default = new(0);

    public Commission(decimal percentage)
    {
        if (percentage < 0 || percentage > 100)
            throw new ArgumentOutOfRangeException(nameof(percentage), "Commission must be between 0 and 100");
        Percentage = percentage;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Percentage;
    }

    public override string ToString() => $"{Percentage}%";
}
