namespace SlotSim.Core.Simulation;

/// <summary>
/// Integer totals collected by one batch. Integer sums are exact, so merging batches in
/// any order gives the same result.
/// </summary>
internal sealed class SimulationTally
{
    public long Games { get; private set; }

    public long FreeGameTriggers { get; private set; }

    public long FreeGamesPlayed { get; private set; }

    public long FreeGameRetriggers { get; private set; }

    public long BaseGameWin { get; private set; }

    public long FreeGameWin { get; private set; }

    public Int128 SumOfSquaredGameWins { get; private set; }

    public long WinningGames { get; private set; }

    public long MaxGameWin { get; private set; }

    public long LongestFreeGameSequence { get; private set; }

    public void AddGame(long baseWin, long freeWin, long freeGamesPlayed, long retriggers)
    {
        var gameWin = baseWin + freeWin;

        Games++;
        BaseGameWin += baseWin;
        FreeGameWin += freeWin;
        SumOfSquaredGameWins += (Int128)gameWin * gameWin;
        FreeGamesPlayed += freeGamesPlayed;
        FreeGameRetriggers += retriggers;

        if (freeGamesPlayed > 0)
        {
            FreeGameTriggers++;
        }

        if (gameWin > 0)
        {
            WinningGames++;
        }

        MaxGameWin = Math.Max(MaxGameWin, gameWin);
        LongestFreeGameSequence = Math.Max(LongestFreeGameSequence, freeGamesPlayed);
    }

    public void Merge(SimulationTally other)
    {
        Games += other.Games;
        FreeGameTriggers += other.FreeGameTriggers;
        FreeGamesPlayed += other.FreeGamesPlayed;
        FreeGameRetriggers += other.FreeGameRetriggers;
        BaseGameWin += other.BaseGameWin;
        FreeGameWin += other.FreeGameWin;
        SumOfSquaredGameWins += other.SumOfSquaredGameWins;
        WinningGames += other.WinningGames;
        MaxGameWin = Math.Max(MaxGameWin, other.MaxGameWin);
        LongestFreeGameSequence = Math.Max(LongestFreeGameSequence, other.LongestFreeGameSequence);
    }
}
