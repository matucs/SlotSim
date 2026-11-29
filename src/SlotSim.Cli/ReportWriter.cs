using System.Globalization;
using SlotSim.Core.Analysis;
using SlotSim.Core.Mathematics;
using SlotSim.Core.Model;
using SlotSim.Core.Simulation;

namespace SlotSim.Cli;

/// <summary>Writes the human-readable report. All numbers use the invariant culture.</summary>
internal sealed class ReportWriter(TextWriter output)
{
    private const int LabelWidth = 36;

    public void WriteMachine(MachineDefinition machine)
    {
        Heading($"Machine: {machine.Name}");
        Row("Reels", $"{string.Join(" x ", machine.Reels.Select(r => r.Length))} = {machine.CombinationCount:N0} combinations");
        Row("Bet per game", F($"{machine.Bet}"));
        Row("Wild / scatter", $"{machine.Wild?.Name ?? "-"} / {machine.Scatter?.Name ?? "-"}");
        output.WriteLine();
    }

    public void WriteExact(ExactAnalysis exact)
    {
        Heading($"Exact analysis ({exact.EvaluatedCombinations:N0} weighted symbol combinations)");
        Row("Free games started per game", $"{Exact(exact.FreeGameTriggerProbability, Percent(exact.FreeGameTriggerProbability.ToDouble(), 4))}");
        Row("Average win per game", $"{Exact(exact.ExpectedWinPerBaseGame, F($"{exact.ExpectedWinPerBaseGame.ToDouble():F6}"))}");
        Row("Return to player", Percent(exact.ReturnToPlayer.ToDouble(), 4));
        Row("Cash win per spin  c", Exact(exact.ExpectedSpinWin, F($"{exact.ExpectedSpinWin.ToDouble():F6}")));
        Row("Free games per spin  m", Exact(exact.ExpectedFreeGamesPerSpin, F($"{exact.ExpectedFreeGamesPerSpin.ToDouble():F6}")));
        Row("Free games per game  m/(1-m)", Exact(exact.ExpectedFreeGamesPerBaseGame, F($"{exact.ExpectedFreeGamesPerBaseGame.ToDouble():F6}")));
        Row("Spins with a cash win", Percent(exact.HitProbability.ToDouble(), 4));
        Row("Standard deviation per game", F($"{exact.StandardDeviationPerBaseGame:F4}"));
        output.WriteLine();
    }

    public void WriteSimulation(SimulationResult sim, ExactAnalysis? exact, int threads)
    {
        Heading(F($"Simulation ({sim.Games:N0} games, seed {sim.Seed}, {sim.Batches} batches, {threads} threads)"));

        var trigger = sim.FreeGameTriggerRateInterval;
        Row(
            "Free games started per game",
            $"{Percent(trigger.Estimate, 4)} ± {Percent(trigger.HalfWidth, 4)}{Compare(trigger, exact?.FreeGameTriggerProbability, v => Percent(v, 4))}");

        var win = sim.AverageWinInterval;
        Row(
            "Average win per game",
            F($"{win.Estimate:F6} ± {win.HalfWidth:F6}") + Compare(win, exact?.ExpectedWinPerBaseGame, v => F($"{v:F6}")));

        Row("Return to player", $"{Percent(sim.ReturnToPlayer, 4)} ± {Percent(sim.ReturnToPlayerInterval.HalfWidth, 4)}");
        Row("Free games per game", F($"{sim.FreeGamesPerGame:F6}"));
        Row("Games with a cash win", Percent(sim.HitRate, 4));
        Row("Standard deviation per game", F($"{sim.StandardDeviationPerGame:F4}"));
        Row("Total bet / total win", F($"{sim.TotalBet:N0} / {sim.TotalWin:N0} (free games: {sim.FreeGameWin:N0})"));
        Row("Biggest win in one game", F($"{sim.MaxGameWin:N0}"));
        Row("Longest free-game sequence", F($"{sim.LongestFreeGameSequence:N0} games"));
        Row("Spins played", F($"{sim.Spins:N0} ({sim.FreeGamesPlayed:N0} free, {sim.FreeGameRetriggers:N0} retriggers)"));
        Row("Time", F($"{sim.Elapsed.TotalSeconds:F2} s ({sim.SpinsPerSecond / 1e6:F1} M spins/s)"));
        output.WriteLine();
    }

    public void WriteAnswers(MachineDefinition machine, ExactAnalysis? exact, SimulationResult? sim)
    {
        Heading("Answers");

        var q1 = exact is not null
            ? $"{Percent(exact.FreeGameTriggerProbability.ToDouble(), 2)} of paid games (exactly {exact.FreeGameTriggerProbability})"
            : $"{Percent(sim!.FreeGameTriggerRate, 4)} ± {Percent(sim.FreeGameTriggerRateInterval.HalfWidth, 4)} of paid games (simulated)";
        output.WriteLine($"  1. A free-game sequence starts in {q1}.");

        var q2 = exact is not null
            ? F($"€ {exact.ExpectedWinPerBaseGame.ToDouble():F4} per € {machine.Bet} game (exactly {exact.ExpectedWinPerBaseGame}, RTP {Percent(exact.ReturnToPlayer.ToDouble(), 2)})")
            : F($"€ {sim!.AverageWinPerGame:F4} ± {sim.AverageWinInterval.HalfWidth:F4} per € {machine.Bet} game (simulated, RTP {Percent(sim.ReturnToPlayer, 2)})");
        output.WriteLine($"  2. The machine pays on average {q2}.");
    }

    private static string Exact(Rational value, string approximation) =>
        value.Denominator.IsOne ? approximation : $"{value} = {approximation}";

    private static string Compare(ConfidenceInterval interval, Rational? exact, Func<double, string> format)
    {
        if (exact is null)
        {
            return string.Empty;
        }

        var value = exact.Value.ToDouble();
        var verdict = interval.Contains(value) ? "inside" : "OUTSIDE";
        return $"   exact {format(value)}, {verdict} the 95% interval";
    }

    private static string Percent(double value, int decimals) =>
        (value * 100).ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) + " %";

    private static string F(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private void Heading(string text) => output.WriteLine(text);

    private void Row(string label, string value) => output.WriteLine($"  {label.PadRight(LabelWidth)}{value}");
}
