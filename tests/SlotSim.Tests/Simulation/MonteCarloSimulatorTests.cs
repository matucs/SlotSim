using SlotSim.Core.Analysis;
using SlotSim.Core.Configuration;
using SlotSim.Core.Model;
using SlotSim.Core.Simulation;

namespace SlotSim.Tests.Simulation;

public sealed class MonteCarloSimulatorTests
{
    private static readonly SimulationOptions Small = new() { Games = 200_000, Seed = 12345, Batches = 16 };

    [Fact]
    public void Same_seed_gives_the_same_result()
    {
        var a = Raw(MonteCarloSimulator.Run(TaskMachine.Definition, Small));
        var b = Raw(MonteCarloSimulator.Run(TaskMachine.Definition, Small));

        Assert.Equal(a, b);
    }

    [Fact]
    public void Different_seeds_give_different_results()
    {
        var a = Raw(MonteCarloSimulator.Run(TaskMachine.Definition, Small));
        var b = Raw(MonteCarloSimulator.Run(TaskMachine.Definition, Small with { Seed = 54321 }));

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Result_does_not_depend_on_the_number_of_threads()
    {
        var oneThread = Raw(MonteCarloSimulator.Run(TaskMachine.Definition, Small with { MaxDegreeOfParallelism = 1 }));
        var manyThreads = Raw(MonteCarloSimulator.Run(TaskMachine.Definition, Small with { MaxDegreeOfParallelism = 8 }));

        Assert.Equal(oneThread, manyThreads);
    }

    [Theory]
    [InlineData(1_001, 10)]
    [InlineData(3, 256)]
    public void Plays_exactly_the_requested_number_of_games(long games, int batches)
    {
        var result = MonteCarloSimulator.Run(TaskMachine.Definition, new SimulationOptions { Games = games, Batches = batches });

        Assert.Equal(games, result.Games);
        Assert.Equal(Math.Min(games, batches), result.Batches);
    }

    /// <summary>
    /// The simulation must agree with the exact analysis. With a fixed seed the check is
    /// deterministic; the band of 4 standard errors keeps it independent of a lucky seed.
    /// </summary>
    [Fact]
    public void Converges_to_the_exact_values_of_the_task_machine()
    {
        var exact = ExactCalculator.Analyze(TaskMachine.Definition);
        var result = MonteCarloSimulator.Run(TaskMachine.Definition, new SimulationOptions { Games = 2_000_000, Seed = 7 });

        AssertWithin(exact.ReturnToPlayer.ToDouble(), result.ReturnToPlayer, result.StandardErrorOfAverageWin);
        AssertWithin(
            exact.FreeGameTriggerProbability.ToDouble(),
            result.FreeGameTriggerRate,
            result.FreeGameTriggerRateInterval.HalfWidth / ConfidenceInterval.Z95);
        Assert.Equal(exact.ExpectedFreeGamesPerBaseGame.ToDouble(), result.FreeGamesPerGame, 2);
        Assert.Equal(exact.StandardDeviationPerBaseGame, result.StandardDeviationPerGame, 1);
    }

    [Fact]
    public void Converges_to_the_exact_value_of_a_small_machine_with_retriggers()
    {
        // Reels [A, S] x [A, S]: exact E[T] = 4/3, 1/3 free games per base game.
        var machine = Machine("""[ ["A", "S"], ["A", "S"] ]""");
        var result = MonteCarloSimulator.Run(machine, new SimulationOptions { Games = 1_000_000, Seed = 3 });

        AssertWithin(4.0 / 3, result.AverageWinPerGame, result.StandardErrorOfAverageWin);
        Assert.Equal(1.0 / 3, result.FreeGamesPerGame, 2);
        Assert.True(result.FreeGameRetriggers > 0);
    }

    [Fact]
    public void A_machine_that_always_wins_has_no_variance()
    {
        var result = MonteCarloSimulator.Run(Machine("""[ ["A"], ["A"] ]"""), new SimulationOptions { Games = 1_000 });

        Assert.Equal(4.0, result.AverageWinPerGame);
        Assert.Equal(0, result.StandardDeviationPerGame);
        Assert.Equal(0, result.FreeGameTriggers);
        Assert.Equal(1.0, result.HitRate);
        Assert.Equal(4, result.MaxGameWin);
    }

    [Fact]
    public void Stops_when_free_game_sequences_never_end()
    {
        var options = new SimulationOptions { Games = 10, MaxFreeGamesPerSequence = 1_000 };

        var ex = Assert.Throws<InvalidOperationException>(() => MonteCarloSimulator.Run(Machine("""[ ["S"], ["S"] ]"""), options));
        Assert.Contains("do not end", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Honors_cancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(
            () => MonteCarloSimulator.Run(TaskMachine.Definition, Small, cancellationToken: cts.Token));
    }

    [Fact]
    public void Reports_progress_up_to_the_total_number_of_games()
    {
        var reported = new List<long>();
        var progress = new SynchronousProgress(value => { lock (reported) { reported.Add(value); } });

        MonteCarloSimulator.Run(TaskMachine.Definition, Small, progress);

        Assert.Equal(Small.Batches, reported.Count);
        Assert.Equal(Small.Games, reported.Max());
    }

    [Theory]
    [InlineData(0, 1, 1, 1)]
    [InlineData(1, 0, 1, 1)]
    [InlineData(1, 1, 0, 1)]
    [InlineData(1, 1, 1, 0)]
    public void Rejects_invalid_options(long games, int batches, int threads, long maxFreeGames)
    {
        var options = new SimulationOptions
        {
            Games = games,
            Batches = batches,
            MaxDegreeOfParallelism = threads,
            MaxFreeGamesPerSequence = maxFreeGames,
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => MonteCarloSimulator.Run(TaskMachine.Definition, options));
    }

    private static void AssertWithin(double expected, double actual, double standardError)
    {
        Assert.True(
            Math.Abs(actual - expected) <= 4 * standardError,
            $"expected {expected:F6}, got {actual:F6} (|diff| = {Math.Abs(actual - expected):F6}, 4·SE = {4 * standardError:F6})");
    }

    /// <summary>Everything except the timing.</summary>
    private static SimulationResult Raw(SimulationResult result) => result with { Elapsed = TimeSpan.Zero };

    private static MachineDefinition Machine(string reels) => MachineDefinitionLoader.FromJson($$"""
        {
          "bet": 1,
          "symbols": [ { "name": "A", "kind": "Regular" }, { "name": "S", "kind": "Scatter" } ],
          "reels": {{reels}},
          "linePays": { "A": 4 },
          "scatterPays": [ { "count": 2, "freeGames": 1 } ]
        }
        """);

    private sealed class SynchronousProgress(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }
}
