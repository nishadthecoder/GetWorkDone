using FluentAssertions;
using GetWorkDone.Domain.SharedKernel;

namespace GetWorkDone.UnitTests.SharedKernel;

public sealed class MoneyTests
{
    [Fact]
    public void From_RoundsToTwoDecimalPlaces_UsingBankersRounding()
    {
        // 2.345 -> 2.34 (to even), 2.355 -> 2.36 (to even)
        Money.From(2.345m, "INR").Amount.Should().Be(2.34m);
        Money.From(2.355m, "INR").Amount.Should().Be(2.36m);
    }

    [Fact]
    public void From_NormalisesCurrencyToUpperCase()
    {
        Money.From(10m, "inr").Currency.Should().Be("INR");
    }

    [Theory]
    [InlineData("")]
    [InlineData("IN")]
    [InlineData("INRR")]
    [InlineData("I1R")]
    [InlineData(null)]
    public void From_RejectsInvalidCurrencyCodes(string? currency)
    {
        var act = () => Money.From(10m, currency!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Add_WithSameCurrency_SumsAmounts()
    {
        var result = Money.From(10.50m, "INR").Add(Money.From(4.25m, "INR"));

        result.Amount.Should().Be(14.75m);
        result.Currency.Should().Be("INR");
    }

    [Fact]
    public void Add_WithDifferentCurrency_Throws()
    {
        var act = () => Money.From(10m, "INR").Add(Money.From(10m, "USD"));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*different currencies*");
    }

    [Fact]
    public void Subtract_CanProduceNegativeAmount_ForRefunds()
    {
        var result = Money.From(10m, "INR").Subtract(Money.From(25m, "INR"));

        result.Amount.Should().Be(-15m);
        result.IsNegative.Should().BeTrue();
    }

    [Fact]
    public void Multiply_ByQuantity_ScalesAmount()
    {
        Money.From(120.00m, "INR").Multiply(2.5m).Amount.Should().Be(300.00m);
    }

    [Fact]
    public void Comparison_Operators_RespectCurrency()
    {
        var small = Money.From(10m, "INR");
        var large = Money.From(20m, "INR");
        var sameAsSmall = Money.From(10m, "INR");

        (small < large).Should().BeTrue();
        (large > small).Should().BeTrue();
        (small <= sameAsSmall).Should().BeTrue();
        (small >= sameAsSmall).Should().BeTrue();
    }

    [Fact]
    public void TryParse_RejectsCultureSpecificSeparators()
    {
        // "1,50" is ambiguous across cultures and must not be silently accepted.
        Money.TryParse("1,50", "INR", out _).Should().BeFalse();
    }

    [Fact]
    public void TryParse_AcceptsInvariantDecimal()
    {
        Money.TryParse("1234.56", "INR", out var money).Should().BeTrue();

        money.Amount.Should().Be(1234.56m);
        money.Currency.Should().Be("INR");
    }

    [Fact]
    public void TryParse_RejectsGarbage()
    {
        Money.TryParse("not-a-number", "INR", out _).Should().BeFalse();
        Money.TryParse(null, "INR", out _).Should().BeFalse();
        Money.TryParse("   ", "INR", out _).Should().BeFalse();
    }

    [Fact]
    public void Zero_HasZeroAmount_AndIsZero()
    {
        var zero = Money.Zero("INR");

        zero.Amount.Should().Be(0m);
        zero.IsZero.Should().BeTrue();
    }

    [Fact]
    public void ToString_UsesInvariantFormatting()
    {
        Money.From(1234.5m, "INR").ToString().Should().Be("1234.50 INR");
    }
}
