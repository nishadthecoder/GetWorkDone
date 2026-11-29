using System.Globalization;

namespace GetWorkDone.Domain.SharedKernel;

/// <summary>
/// A monetary amount in a single ISO-4217 currency.
/// <para>
/// Backed by <see cref="decimal"/> — never <c>double</c> or <c>float</c>.
/// Arithmetic between different currencies throws; there is no implicit
/// conversion. Rounding is explicit via <see cref="Round"/>.
/// </para>
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    /// <summary>Maximum number of decimal places persisted (numeric(18,2)).</summary>
    public const int Scale = 2;

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>Signed amount. Negative values represent refunds, reversals or debits.</summary>
    public decimal Amount { get; }

    /// <summary>Uppercase ISO-4217 alphabetic code, e.g. <c>INR</c>.</summary>
    public string Currency { get; }

    public static Money Zero(string currency) => new(0m, Normalise(currency));

    public static Money From(decimal amount, string currency) =>
        new(Round(amount), Normalise(currency));

    /// <summary>
    /// Parses a decimal amount from an invariant-culture string. Rejects
    /// culture-specific separators so client input cannot be misread.
    /// </summary>
    public static bool TryParse(string? amount, string currency, out Money money)
    {
        money = default;

        if (string.IsNullOrWhiteSpace(amount)) return false;

        if (!decimal.TryParse(
                amount,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var parsed))
        {
            return false;
        }

        if (!IsValidCurrency(currency)) return false;

        money = From(parsed, currency);
        return true;
    }

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return From(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        return From(Amount - other.Amount, Currency);
    }

    /// <summary>Multiplies by a non-negative quantity (e.g. hours, units).</summary>
    public Money Multiply(decimal factor) => From(Amount * factor, Currency);

    public Money Negate() => From(-Amount, Currency);

    public bool IsZero => Amount == 0m;

    public bool IsNegative => Amount < 0m;

    public bool IsPositive => Amount > 0m;

    public int CompareTo(Money other)
    {
        EnsureSameCurrency(other);
        return Amount.CompareTo(other.Amount);
    }

    public static Money operator +(Money left, Money right) => left.Add(right);

    public static Money operator -(Money left, Money right) => left.Subtract(right);

    public static Money operator *(Money money, decimal factor) => money.Multiply(factor);

    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;

    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;

    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;

    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;

    /// <summary>Banker's rounding to <see cref="Scale"/> decimal places.</summary>
    public static decimal Round(decimal amount) =>
        Math.Round(amount, Scale, MidpointRounding.ToEven);

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Amount:0.00} {Currency}");

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Cannot combine amounts in different currencies ({Currency} and {other.Currency}).");
        }
    }

    private static string Normalise(string currency)
    {
        if (!IsValidCurrency(currency))
        {
            throw new ArgumentException(
                "Currency must be a 3-letter ISO-4217 alphabetic code.",
                nameof(currency));
        }

        return currency.ToUpperInvariant();
    }

    private static bool IsValidCurrency(string? currency) =>
        currency is { Length: 3 } && currency.All(char.IsAsciiLetter);
}
