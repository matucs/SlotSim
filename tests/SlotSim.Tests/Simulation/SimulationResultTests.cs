using SlotSim.Core.Simulation;

namespace SlotSim.Tests.Simulation;

public sealed class SimulationResultTests
{
    /// <summary>Four games winning 0, 0, 4 and 4, one of which started free games.</summary>
    private static readonly SimulationResult Sample = new()
    {
        Games = 4,
        Bet = 2,
        FreeGameTriggers = 1,
        FreeGamesPlayed = 5,
        FreeGameRetriggers = 0,
        BaseGameWin = 4,
        FreeGameWin = 4,
        SumOfSquaredGameWins = 32,
        WinningGames = 2,
        MaxGameWin = 4,
        LongestFreeGameSequence = 5,
        Elapsed = TimeSpan.FromSeconds(3),
    };

    [Fact]
    public void Derives_totals_and_rates()
    {
        Assert.Equal(8, Sample.TotalWin);
        Assert.Equal(8, Sample.TotalBet);
        Assert.Equal(9, Sample.Spins);
        Assert.Equal(3.0, Sample.SpinsPerSecond);
        Assert.Equal(0.25, Sample.FreeGameTriggerRate);
        Assert.Equal(1.25, Sample.FreeGamesPerGame);
        Assert.Equal(0.5, Sample.HitRate);
        Assert.Equal(2.0, Sample.AverageWinPerGame);
        Assert.Equal(1.0, Sample.ReturnToPlayer);
    }

    [Fact]
    public void Uses_the_sample_standard_deviation()
    {
        // mean 2, Σ(x - mean)² = 16, sample variance 16/3.
        Assert.Equal(Math.Sqrt(16.0 / 3), Sample.StandardDeviationPerGame, 12);
        Assert.Equal(Math.Sqrt(16.0 / 3) / 2, Sample.StandardErrorOfAverageWin, 12);
    }

    [Fact]
    public void Builds_95_percent_intervals()
    {
        var se = Math.Sqrt(16.0 / 3) / 2;

        Assert.Equal(2.0, Sample.AverageWinInterval.Estimate);
        Assert.Equal(ConfidenceInterval.Z95 * se, Sample.AverageWinInterval.HalfWidth, 12);
        Assert.Equal(ConfidenceInterval.Z95 * se / 2, Sample.ReturnToPlayerInterval.HalfWidth, 12);
        Assert.Equal(ConfidenceInterval.Z95 * Math.Sqrt(0.25 * 0.75 / 4), Sample.FreeGameTriggerRateInterval.HalfWidth, 12);
    }

    [Fact]
    public void Standard_deviation_of_a_single_game_is_zero()
    {
        var single = Sample with { Games = 1, SumOfSquaredGameWins = 64, BaseGameWin = 8, FreeGameWin = 0 };

        Assert.Equal(0, single.StandardDeviationPerGame);
    }

    [Theory]
    [InlineData(4.5063, 0.01, 780_000, 781_000)]
    [InlineData(4.5063, 0.001, 78_000_000, 78_010_000)]
    public void Estimates_the_games_needed_for_a_precision(double sigma, double halfWidth, long min, long max)
    {
        Assert.InRange(SimulationResult.RequiredGames(sigma, halfWidth), min, max);
    }

    [Fact]
    public void Confidence_interval_bounds()
    {
        var ci = new ConfidenceInterval(1.0, 0.1);

        Assert.Equal(0.9, ci.Lower, 12);
        Assert.Equal(1.1, ci.Upper, 12);
        Assert.True(ci.Contains(1.05));
        Assert.False(ci.Contains(1.2));
    }
}
