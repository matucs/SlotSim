using SlotSim.Core.Mathematics;

namespace SlotSim.Core.Analysis;

/// <summary>
/// Exact figures for a machine. "Spin" means one evaluation of the reels (paid or free);
/// "base game" means one paid game together with every free game it leads to.
/// </summary>
public sealed record ExactAnalysis
{
    /// <summary>Number of equally likely reel stop combinations.</summary>
    public required long Combinations { get; init; }

    /// <summary>Distinct symbol combinations actually evaluated (weighted by multiplicity).</summary>
    public required long EvaluatedCombinations { get; init; }

    public required int Bet { get; init; }

    /// <summary>P(a spin awards free games). For a base game: the chance a free-game sequence starts.</summary>
    public required Rational FreeGameTriggerProbability { get; init; }

    /// <summary>P(a spin has a cash win).</summary>
    public required Rational HitProbability { get; init; }

    /// <summary>c = E[cash win of one spin].</summary>
    public required Rational ExpectedSpinWin { get; init; }

    /// <summary>m = E[free games awarded by one spin].</summary>
    public required Rational ExpectedFreeGamesPerSpin { get; init; }

    /// <summary>E[free games played per base game] = m / (1 - m).</summary>
    public required Rational ExpectedFreeGamesPerBaseGame { get; init; }

    /// <summary>E[total cash win per base game] = c / (1 - m).</summary>
    public required Rational ExpectedWinPerBaseGame { get; init; }

    /// <summary>Var[total cash win per base game].</summary>
    public required Rational VariancePerBaseGame { get; init; }

    /// <summary>Return to player: expected win per base game divided by the bet.</summary>
    public Rational ReturnToPlayer => ExpectedWinPerBaseGame / Bet;

    public double StandardDeviationPerBaseGame => Math.Sqrt(VariancePerBaseGame.ToDouble());
}
