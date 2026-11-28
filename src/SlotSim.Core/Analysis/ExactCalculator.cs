using System.Numerics;
using SlotSim.Core.Evaluation;
using SlotSim.Core.Mathematics;
using SlotSim.Core.Model;

namespace SlotSim.Core.Analysis;

/// <summary>
/// Computes the exact probabilities, expected win and variance of a machine.
/// </summary>
/// <remarks>
/// <para>
/// <b>Enumeration.</b> The outcome of a spin depends only on the symbols on the line, not on
/// the stop positions. So instead of all <c>Π reel lengths</c> stop combinations, each
/// combination of distinct symbols is evaluated once and weighted by
/// <c>Π (occurrences of the symbol on reel i)</c>. For the task machine that is 343 instead of
/// 8 000 evaluations; for 5 reels of 100 stops with ~10 symbols it is ~10^5 instead of 10^10.
/// </para>
/// <para>
/// <b>Free games.</b> Free games use the same reels and pay table as paid games, so every
/// spin has the same distribution of (cash win X, free games K). Let T be the total cash win
/// of a spin including all free games it leads to. Then
/// <c>T = X + T_1 + ... + T_K</c> with T_i independent copies of T, which gives
/// <code>
/// E[T]  = c / (1 - m)                                        c = E[X], m = E[K]
/// E[T²] = (E[X²] + 2·E[T]·E[XK] + (E[K²] - m)·E[T]²) / (1 - m)
/// </code>
/// Both require m &lt; 1; otherwise free-game sequences do not end on average.
/// </para>
/// </remarks>
public static class ExactCalculator
{
    public static ExactAnalysis Analyze(MachineDefinition machine)
    {
        ArgumentNullException.ThrowIfNull(machine);

        var sums = Enumerate(machine);
        var n = new Rational(machine.CombinationCount, 1);

        var c = sums.Win / n;
        var m = sums.FreeGames / n;

        if (m >= Rational.One)
        {
            throw new InvalidOperationException(
                $"Each spin awards {m} free games on average (>= 1), so free-game sequences do not end on average " +
                "and the expected win per base game is infinite.");
        }

        var oneMinusM = Rational.One - m;
        var mean = c / oneMinusM;
        var secondMoment =
            ((sums.WinSquared / n) + (2 * mean * (sums.WinTimesFreeGames / n)) + (((sums.FreeGamesSquared / n) - m) * mean * mean))
            / oneMinusM;

        return new ExactAnalysis
        {
            Combinations = machine.CombinationCount,
            EvaluatedCombinations = sums.Evaluated,
            Bet = machine.Bet,
            FreeGameTriggerProbability = sums.TriggerWeight / n,
            HitProbability = sums.HitWeight / n,
            ExpectedSpinWin = c,
            ExpectedFreeGamesPerSpin = m,
            ExpectedFreeGamesPerBaseGame = m / oneMinusM,
            ExpectedWinPerBaseGame = mean,
            VariancePerBaseGame = secondMoment - (mean * mean),
        };
    }

    private static Sums Enumerate(MachineDefinition machine)
    {
        var evaluator = new SpinEvaluator(machine);

        // For each reel: its distinct symbols and how often each occurs.
        var reels = machine.Reels
            .Select(reel => reel.Stops
                .GroupBy(s => s.Id)
                .Select(g => (SymbolId: g.Key, Count: (long)g.Count()))
                .ToArray())
            .ToArray();

        var sums = new Sums();
        var index = new int[reels.Length];
        var line = new int[reels.Length];

        while (true)
        {
            long weight = 1;
            for (var r = 0; r < reels.Length; r++)
            {
                var (symbolId, count) = reels[r][index[r]];
                line[r] = symbolId;
                weight *= count;
            }

            sums.Add(evaluator.EvaluateSymbolIds(line), weight);

            // Advance the "odometer" over the per-reel symbol lists.
            var reelIndex = reels.Length - 1;
            while (reelIndex >= 0 && ++index[reelIndex] == reels[reelIndex].Length)
            {
                index[reelIndex] = 0;
                reelIndex--;
            }

            if (reelIndex < 0)
            {
                return sums;
            }
        }
    }

    /// <summary>Weighted sums over all combinations; dividing by the combination count gives expectations.</summary>
    private sealed class Sums
    {
        public long Evaluated { get; private set; }

        public BigInteger Win { get; private set; }

        public BigInteger WinSquared { get; private set; }

        public BigInteger FreeGames { get; private set; }

        public BigInteger FreeGamesSquared { get; private set; }

        public BigInteger WinTimesFreeGames { get; private set; }

        public BigInteger TriggerWeight { get; private set; }

        public BigInteger HitWeight { get; private set; }

        public void Add(SpinOutcome outcome, long weight)
        {
            BigInteger w = weight;
            BigInteger x = outcome.Win;
            BigInteger k = outcome.FreeGames;

            Evaluated++;
            Win += w * x;
            WinSquared += w * x * x;
            FreeGames += w * k;
            FreeGamesSquared += w * k * k;
            WinTimesFreeGames += w * x * k;

            if (outcome.TriggersFreeGames)
            {
                TriggerWeight += w;
            }

            if (outcome.Win > 0)
            {
                HitWeight += w;
            }
        }
    }
}
