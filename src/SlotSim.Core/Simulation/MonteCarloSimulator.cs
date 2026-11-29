using System.Diagnostics;
using System.Runtime.ExceptionServices;
using SlotSim.Core.Evaluation;
using SlotSim.Core.Model;
using SlotSim.Core.Randomness;

namespace SlotSim.Core.Simulation;

/// <summary>
/// Plays the machine game by game, as the task describes: a paid spin, then the free-game
/// sequence it starts, extended whenever a free spin awards more free games.
/// </summary>
/// <remarks>
/// The games are split into a fixed number of batches. Batch <c>b</c> draws from the seed's
/// stream after <c>b</c> jumps of 2^128 steps, so batches never share random numbers and the
/// result is the same whatever the number of threads or the order batches finish in.
/// </remarks>
public static class MonteCarloSimulator
{
    public static SimulationResult Run(
        MachineDefinition machine,
        SimulationOptions options,
        IProgress<long>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        var evaluator = new SpinEvaluator(machine);
        var reelLengths = machine.Reels.Select(r => r.Length).ToArray();
        var batches = (int)Math.Min(options.Batches, options.Games);
        var streams = CreateStreams(options.Seed, batches);
        var tallies = new SimulationTally[batches];
        long gamesDone = 0;

        var stopwatch = Stopwatch.StartNew();
        try
        {
            Parallel.For(
                0,
                batches,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = options.MaxDegreeOfParallelism,
                    CancellationToken = cancellationToken,
                },
                b =>
                {
                    var games = (options.Games / batches) + (b < options.Games % batches ? 1 : 0);
                    tallies[b] = RunBatch(evaluator, reelLengths, streams[b], games, options.MaxFreeGamesPerSequence, cancellationToken);
                    progress?.Report(Interlocked.Add(ref gamesDone, games));
                });
        }
        catch (AggregateException ex)
        {
            // Several batches can fail for the same reason; surface the first failure as is.
            ExceptionDispatchInfo.Capture(ex.Flatten().InnerExceptions[0]).Throw();
            throw;
        }

        stopwatch.Stop();

        var total = new SimulationTally();
        foreach (var tally in tallies)
        {
            total.Merge(tally);
        }

        return new SimulationResult
        {
            Games = total.Games,
            Bet = machine.Bet,
            FreeGameTriggers = total.FreeGameTriggers,
            FreeGamesPlayed = total.FreeGamesPlayed,
            FreeGameRetriggers = total.FreeGameRetriggers,
            BaseGameWin = total.BaseGameWin,
            FreeGameWin = total.FreeGameWin,
            SumOfSquaredGameWins = total.SumOfSquaredGameWins,
            WinningGames = total.WinningGames,
            MaxGameWin = total.MaxGameWin,
            LongestFreeGameSequence = total.LongestFreeGameSequence,
            Seed = options.Seed,
            Batches = batches,
            Elapsed = stopwatch.Elapsed,
        };
    }

    private static Xoshiro256StarStar[] CreateStreams(ulong seed, int count)
    {
        var streams = new Xoshiro256StarStar[count];
        var rng = new Xoshiro256StarStar(seed);

        for (var i = 0; i < count; i++)
        {
            streams[i] = rng.Clone();
            rng.Jump();
        }

        return streams;
    }

    private static SimulationTally RunBatch(
        SpinEvaluator evaluator,
        int[] reelLengths,
        Xoshiro256StarStar rng,
        long games,
        long maxFreeGames,
        CancellationToken cancellationToken)
    {
        var tally = new SimulationTally();
        Span<int> stops = stackalloc int[reelLengths.Length];

        for (long game = 0; game < games; game++)
        {
            if ((game & 0xFFFF) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var paid = Spin(evaluator, reelLengths, rng, stops);

            long remaining = paid.FreeGames;
            long played = 0;
            long freeWin = 0;
            long retriggers = 0;

            while (remaining > 0)
            {
                remaining--;
                if (++played > maxFreeGames)
                {
                    throw new InvalidOperationException(
                        $"A free-game sequence exceeded {maxFreeGames:N0} games. The machine probably awards " +
                        "one free game or more per spin on average, so sequences do not end.");
                }

                var free = Spin(evaluator, reelLengths, rng, stops);
                freeWin += free.Win;
                remaining += free.FreeGames;

                if (free.TriggersFreeGames)
                {
                    retriggers++;
                }
            }

            tally.AddGame(paid.Win, freeWin, played, retriggers);
        }

        return tally;
    }

    private static SpinOutcome Spin(SpinEvaluator evaluator, int[] reelLengths, Xoshiro256StarStar rng, Span<int> stops)
    {
        for (var r = 0; r < reelLengths.Length; r++)
        {
            stops[r] = rng.NextInt(reelLengths[r]);
        }

        return evaluator.EvaluateStops(stops);
    }
}
