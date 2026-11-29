using SlotSim.Core.Randomness;

namespace SlotSim.Tests.Randomness;

/// <summary>
/// Reference values were produced by an independent transcription of the published C code
/// (xoshiro256starstar.c and splitmix64.c).
/// </summary>
public sealed class Xoshiro256StarStarTests
{
    [Fact]
    public void Matches_reference_output_for_an_explicit_state()
    {
        var rng = Xoshiro256StarStar.FromState(1, 2, 3, 4);

        Assert.Equal(0x2d00UL, rng.NextUInt64());
        Assert.Equal(0x0UL, rng.NextUInt64());
        Assert.Equal(0x5a007080UL, rng.NextUInt64());
        Assert.Equal(0x10e0000000009d80UL, rng.NextUInt64());
    }

    [Fact]
    public void Matches_reference_output_when_seeded_with_splitmix64()
    {
        var rng = new Xoshiro256StarStar(42);

        Assert.Equal(0x15780b2e0c2ec716UL, rng.NextUInt64());
        Assert.Equal(0x6104d9866d113a7eUL, rng.NextUInt64());
        Assert.Equal(0xae17533239e499a1UL, rng.NextUInt64());
    }

    [Fact]
    public void Matches_reference_output_after_a_jump()
    {
        var rng = new Xoshiro256StarStar(42);
        rng.Jump();

        Assert.Equal(0x50086ef83cbf4f4aUL, rng.NextUInt64());
        Assert.Equal(0xba285ec21347d703UL, rng.NextUInt64());
    }

    [Fact]
    public void Clone_continues_the_same_sequence_independently()
    {
        var rng = new Xoshiro256StarStar(7);
        rng.NextUInt64();
        var clone = rng.Clone();

        Assert.Equal(rng.NextUInt64(), clone.NextUInt64());
        clone.NextUInt64();
        Assert.NotEqual(rng.NextUInt64(), clone.NextUInt64());
    }

    [Fact]
    public void Rejects_an_all_zero_state()
    {
        Assert.Throws<ArgumentException>(() => Xoshiro256StarStar.FromState(0, 0, 0, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void NextInt_rejects_non_positive_bounds(int bound)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Xoshiro256StarStar(1).NextInt(bound));
    }

    [Fact]
    public void NextInt_with_bound_one_is_always_zero()
    {
        var rng = new Xoshiro256StarStar(1);

        for (var i = 0; i < 100; i++)
        {
            Assert.Equal(0, rng.NextInt(1));
        }
    }

    /// <summary>
    /// Chi-square goodness-of-fit for 20 equally likely stops (19 degrees of freedom).
    /// The 99.9% quantile of chi²(19) is 43.82; with a fixed seed the test is deterministic.
    /// </summary>
    [Fact]
    public void NextInt_is_uniform_over_twenty_stops()
    {
        const int Bound = 20;
        const int Samples = 2_000_000;
        var rng = new Xoshiro256StarStar(2024);
        var counts = new long[Bound];

        for (var i = 0; i < Samples; i++)
        {
            counts[rng.NextInt(Bound)]++;
        }

        const double Expected = (double)Samples / Bound;
        var chiSquare = counts.Sum(c => (c - Expected) * (c - Expected) / Expected);

        Assert.True(chiSquare < 43.82, $"chi² = {chiSquare:F2}");
    }
}
