using SlotSim.Core.Mathematics;

namespace SlotSim.Tests.Mathematics;

public sealed class RationalTests
{
    [Theory]
    [InlineData(6, 8, 3, 4)]
    [InlineData(-6, 8, -3, 4)]
    [InlineData(6, -8, -3, 4)]
    [InlineData(-6, -8, 3, 4)]
    [InlineData(0, 5, 0, 1)]
    public void Is_normalized_to_lowest_terms_with_a_positive_denominator(long n, long d, long expectedN, long expectedD)
    {
        var r = new Rational(n, d);

        Assert.Equal(expectedN, (long)r.Numerator);
        Assert.Equal(expectedD, (long)r.Denominator);
    }

    [Fact]
    public void Rejects_a_zero_denominator()
    {
        Assert.Throws<DivideByZeroException>(() => new Rational(1, 0));
        Assert.Throws<DivideByZeroException>(() => Rational.One / Rational.Zero);
    }

    [Fact]
    public void Default_value_is_zero()
    {
        Assert.Equal(Rational.Zero, default);
        Assert.Equal(Rational.One, default(Rational) + 1);
    }

    [Fact]
    public void Arithmetic_is_exact()
    {
        var a = new Rational(1, 3);
        var b = new Rational(1, 6);

        Assert.Equal(new Rational(1, 2), a + b);
        Assert.Equal(new Rational(1, 6), a - b);
        Assert.Equal(new Rational(1, 18), a * b);
        Assert.Equal(new Rational(2, 1), a / b);
        Assert.Equal(Rational.One, new Rational(1, 10) * 10);
    }

    [Fact]
    public void Compares_by_value()
    {
        Assert.True(new Rational(1, 3) < new Rational(1, 2));
        Assert.True(new Rational(2, 4) == new Rational(1, 2));
        Assert.True(new Rational(-1, 2) < Rational.Zero);
        Assert.True(Rational.One >= new Rational(3, 3));
    }

    [Theory]
    [InlineData(3397, 3590, "3397/3590")]
    [InlineData(4, 2, "2")]
    [InlineData(-1, 4, "-1/4")]
    public void Formats_as_a_fraction(long n, long d, string expected)
    {
        Assert.Equal(expected, new Rational(n, d).ToString());
    }

    [Fact]
    public void Converts_to_double()
    {
        Assert.Equal(0.25, new Rational(1, 4).ToDouble());
    }
}
