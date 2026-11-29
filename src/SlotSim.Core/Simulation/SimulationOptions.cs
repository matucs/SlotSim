namespace SlotSim.Core.Simulation;

public sealed record SimulationOptions
{
    /// <summary>Number of paid base games to play.</summary>
    public long Games { get; init; } = 10_000_000;

    public ulong Seed { get; init; } = 1;

    /// <summary>
    /// The games are split into this many batches, each with its own random stream.
    /// Results depend only on (seed, batches, games), never on the number of threads.
    /// </summary>
    public int Batches { get; init; } = 256;

    public int MaxDegreeOfParallelism { get; init; } = Environment.ProcessorCount;

    /// <summary>
    /// Safety limit for one free-game sequence. The task sets no cap, so reaching it does not
    /// truncate the sequence; it stops the run, because it means the machine awards about one
    /// free game or more per spin and sequences would not end.
    /// </summary>
    public long MaxFreeGamesPerSequence { get; init; } = 10_000_000;

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Games, nameof(Games));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Batches, nameof(Batches));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxDegreeOfParallelism, nameof(MaxDegreeOfParallelism));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxFreeGamesPerSequence, nameof(MaxFreeGamesPerSequence));
    }
}
