using SlotSim.Core.Analysis;
using SlotSim.Core.Configuration;
using SlotSim.Core.Evaluation;
using SlotSim.Core.Mathematics;
using SlotSim.Core.Model;

namespace SlotSim.Tests.Analysis;

public sealed class ExactCalculatorTests
{
    private static readonly ExactAnalysis TaskAnalysis = ExactCalculator.Analyze(TaskMachine.Definition);

    [Fact]
    public void Task_machine_starts_free_games_in_1_9_percent_of_games()
    {
        Assert.Equal(new Rational(19, 1000), TaskAnalysis.FreeGameTriggerProbability);
    }

    [Fact]
    public void Task_machine_pays_3397_over_3590_per_one_euro_game()
    {
        Assert.Equal(new Rational(3397, 4000), TaskAnalysis.ExpectedSpinWin);
        Assert.Equal(new Rational(41, 400), TaskAnalysis.ExpectedFreeGamesPerSpin);
        Assert.Equal(new Rational(3397, 3590), TaskAnalysis.ExpectedWinPerBaseGame);
        Assert.Equal(new Rational(3397, 3590), TaskAnalysis.ReturnToPlayer);
        Assert.Equal(0.946240, TaskAnalysis.ReturnToPlayer.ToDouble(), 6);
    }

    [Fact]
    public void Task_machine_has_a_standard_deviation_of_about_4_5_per_game()
    {
        Assert.Equal(4.5063, TaskAnalysis.StandardDeviationPerBaseGame, 4);
    }

    [Fact]
    public void Task_machine_enumerates_distinct_symbols_only()
    {
        Assert.Equal(8000, TaskAnalysis.Combinations);
        Assert.Equal(7 * 7 * 7, TaskAnalysis.EvaluatedCombinations);
    }

    /// <summary>
    /// Independent check of the symbol-weighted enumeration: walk every stop position,
    /// evaluate it directly and compare the per-spin figures.
    /// </summary>
    [Fact]
    public void Matches_a_brute_force_walk_over_every_stop_position()
    {
        var machine = TaskMachine.Definition;
        var evaluator = new SpinEvaluator(machine);
        long win = 0, freeGames = 0, triggers = 0, hits = 0;

        for (var a = 0; a < machine.Reels[0].Length; a++)
        {
            for (var b = 0; b < machine.Reels[1].Length; b++)
            {
                for (var c = 0; c < machine.Reels[2].Length; c++)
                {
                    var outcome = evaluator.EvaluateStops([a, b, c]);
                    win += outcome.Win;
                    freeGames += outcome.FreeGames;
                    triggers += outcome.TriggersFreeGames ? 1 : 0;
                    hits += outcome.Win > 0 ? 1 : 0;
                }
            }
        }

        var n = machine.CombinationCount;
        Assert.Equal(new Rational(win, n), TaskAnalysis.ExpectedSpinWin);
        Assert.Equal(new Rational(freeGames, n), TaskAnalysis.ExpectedFreeGamesPerSpin);
        Assert.Equal(new Rational(triggers, n), TaskAnalysis.FreeGameTriggerProbability);
        Assert.Equal(new Rational(hits, n), TaskAnalysis.HitProbability);
    }

    /// <summary>
    /// Reels [A, S] x [A, S], A A pays 4, S S gives 1 free game.
    /// Per spin: X = 4 w.p. 1/4, K = 1 w.p. 1/4, so c = 1, m = 1/4,
    /// E[T] = 1 / (3/4) = 4/3 and E[T²] = (E[X²] + (E[K²] - m)·E[T]²) / (1 - m) = 4 / (3/4) = 16/3,
    /// giving Var[T] = 16/3 - 16/9 = 32/9.
    /// </summary>
    [Fact]
    public void Matches_a_hand_computed_machine()
    {
        var analysis = ExactCalculator.Analyze(Machine("""[ ["A", "S"], ["A", "S"] ]""", freeGames: 1));

        Assert.Equal(new Rational(1, 4), analysis.FreeGameTriggerProbability);
        Assert.Equal(new Rational(1, 4), analysis.HitProbability);
        Assert.Equal(Rational.One, analysis.ExpectedSpinWin);
        Assert.Equal(new Rational(1, 4), analysis.ExpectedFreeGamesPerSpin);
        Assert.Equal(new Rational(1, 3), analysis.ExpectedFreeGamesPerBaseGame);
        Assert.Equal(new Rational(4, 3), analysis.ExpectedWinPerBaseGame);
        Assert.Equal(new Rational(32, 9), analysis.VariancePerBaseGame);
    }

    [Fact]
    public void Variance_without_free_games_is_the_plain_spin_variance()
    {
        // X = 4 w.p. 1/4, else 0: Var = 16/4 - 1 = 3.
        var analysis = ExactCalculator.Analyze(Machine("""[ ["A", "B"], ["A", "B"] ]""", freeGames: 1));

        Assert.Equal(Rational.Zero, analysis.ExpectedFreeGamesPerSpin);
        Assert.Equal(new Rational(3, 1), analysis.VariancePerBaseGame);
    }

    [Fact]
    public void Rejects_machines_whose_free_game_sequences_never_end_on_average()
    {
        var machine = Machine("""[ ["S"], ["S"] ]""", freeGames: 1);

        var ex = Assert.Throws<InvalidOperationException>(() => ExactCalculator.Analyze(machine));
        Assert.Contains("do not end", ex.Message, StringComparison.Ordinal);
    }

    private static MachineDefinition Machine(string reels, int freeGames) => MachineDefinitionLoader.FromJson($$"""
        {
          "bet": 1,
          "symbols": [
            { "name": "A", "kind": "Regular" },
            { "name": "B", "kind": "Regular" },
            { "name": "S", "kind": "Scatter" }
          ],
          "reels": {{reels}},
          "linePays": { "A": 4 },
          "scatterPays": [ { "count": 2, "freeGames": {{freeGames}} } ]
        }
        """);
}
