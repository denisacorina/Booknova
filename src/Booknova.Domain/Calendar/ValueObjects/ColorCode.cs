using Booknova.SharedKernel;

namespace Booknova.Domain.Calendar.ValueObjects;

public sealed class ColorCode : ValueObject
{
    public string Hex { get; }
    public static readonly ColorCode Default = new("#7C3AED");

    public ColorCode(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex) || !hex.StartsWith('#'))
            throw new ArgumentException("Invalid color hex code", nameof(hex));
        Hex = hex.ToUpperInvariant();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Hex;
    }

    public static implicit operator string(ColorCode color) => color.Hex;
}
