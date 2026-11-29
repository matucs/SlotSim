namespace SlotSim.Core.Simulation;

/// <summary>
/// Raw totals of a simulation run and the statistics derived from them.
/// A "game" is one paid base game including every free game it leads to.
/// </summary>
public sealed record SimulationResult
{
    public required long Games { get; init; }

    public required int Bet { get; init; }

    /// <summary>Base games in which a free-game sequence was started.</summary>
    public required long FreeGameTriggers { get; init; }

    public required long FreeGamesPlayed { get; init; }

    /// <summary>Free games that awarded further free games.</summary>
    public required long FreeGameRetriggers { get; init; }

    /// <summary>Cash won by the paid spins.</summary>
    public required long BaseGameWin { get; init; }

    /// <summary>Cash won during free games.</summary>
    public required long FreeGameWin { get; init; }

    /// <summary>Σ (total win of a game)², used for the variance.</summary>
    public required Int128 SumOfSquaredGameWins { get; init; }

    /// <summary>Games with a total win above zero.</summary>
    public required long WinningGames { get; init; }

    public required long MaxGameWin { get; init; }

    public required long LongestFreeGameSequence { get; init; }

    public ulong Seed { get; init; }

    public int Batches { get; init; }

    public TimeSpan Elapsed { get; init; }

    public long TotalWin => BaseGameWin + FreeGameWin;

    public long TotalBet => Games * Bet;

    /// <summary>Paid spins plus free spins.</summary>
    public long Spins => Games + FreeGamesPlayed;

    public double SpinsPerSecond => Elapsed > TimeSpan.Zero ? Spins / Elapsed.TotalSeconds : double.NaN;

    /// <summary>Share of base games that start a free-game sequence (question 1).</summary>
    public double FreeGameTriggerRate => (double)FreeGameTriggers / Games;

    /// <summary>95% interval of the trigger rate (binomial standard error √(p(1-p)/n)).</summary>
    public ConfidenceInterval FreeGameTriggerRateInterval =>
        ConfidenceInterval.Normal95(FreeGameTriggerRate, Math.Sqrt(FreeGameTriggerRate * (1 - FreeGameTriggerRate) / Games));

    public double FreeGamesPerGame => (double)FreeGamesPlayed / Games;

    public double HitRate => (double)WinningGames / Games;

    /// <summary>Average total win of one paid game (question 2).</summary>
    public double AverageWinPerGame => (double)TotalWin / Games;

    /// <summary>Sample standard deviation of the total win of one game.</summary>
    public double StandardDeviationPerGame
    {
        get
        {
            if (Games < 2)
            {
                return 0;
            }

            var mean = AverageWinPerGame;
            var meanOfSquares = (double)SumOfSquaredGameWins / Games;
            var variance = Math.Max(0, meanOfSquares - (mean * mean)) * Games / (Games - 1);
            return Math.Sqrt(variance);
        }
    }

    public double StandardErrorOfAverageWin => StandardDeviationPerGame / Math.Sqrt(Games);

    public ConfidenceInterval AverageWinInterval =>
        ConfidenceInterval.Normal95(AverageWinPerGame, StandardErrorOfAverageWin);

    public double ReturnToPlayer => AverageWinPerGame / Bet;

    public ConfidenceInterval ReturnToPlayerInterval =>
        new(ReturnToPlayer, AverageWinInterval.HalfWidth / Bet);

    /// <summary>
    /// Games needed so the 95% interval of the average win is ±<paramref name="halfWidth"/>,
    /// from n = (z·σ / halfWidth)².
    /// </summary>
    public static long RequiredGames(double standardDeviation, double halfWidth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(standardDeviation);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(halfWidth);

        var n = ConfidenceInterval.Z95 * standardDeviation / halfWidth;
        return (long)Math.Ceiling(n * n);
    }
}
