namespace SlotSim.Core.Evaluation;

/// <summary>Result of a single spin: the cash win and the number of free games awarded.</summary>
public readonly record struct SpinOutcome(int Win, int FreeGames)
{
    public static SpinOutcome None => default;

    public bool TriggersFreeGames => FreeGames > 0;
}
