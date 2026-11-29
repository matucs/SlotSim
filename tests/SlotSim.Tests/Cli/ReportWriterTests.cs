using SlotSim.Cli;
using SlotSim.Core.Analysis;
using SlotSim.Core.Simulation;

namespace SlotSim.Tests.Cli;

public sealed class ReportWriterTests
{
    private static readonly ExactAnalysis Exact = ExactCalculator.Analyze(TaskMachine.Definition);

    private static readonly SimulationResult Simulation =
        MonteCarloSimulator.Run(TaskMachine.Definition, new SimulationOptions { Games = 1_000_000, Seed = 11 });

    [Fact]
    public void Full_report_answers_both_questions_with_exact_values()
    {
        var text = Write(report =>
        {
            report.WriteMachine(TaskMachine.Definition);
            report.WriteExact(Exact);
            report.WriteSimulation(Simulation, Exact, threads: 4);
            report.WriteAnswers(TaskMachine.Definition, Exact, Simulation);
        });

        Assert.Contains("20 x 20 x 20 = 8,000 combinations", text, StringComparison.Ordinal);
        Assert.Contains("19/1000 = 1.9000 %", text, StringComparison.Ordinal);
        Assert.Contains("3397/3590 = 0.946240", text, StringComparison.Ordinal);
        Assert.Contains("1,000,000 games, seed 11", text, StringComparison.Ordinal);
        Assert.Contains("1. A free-game sequence starts in 1.90 % of paid games (exactly 19/1000).", text, StringComparison.Ordinal);
        Assert.Contains("2. The machine pays on average € 0.9462 per € 1 game (exactly 3397/3590, RTP 94.62 %).", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Simulation_compares_against_the_exact_values()
    {
        var text = Write(report => report.WriteSimulation(Simulation, Exact, threads: 1));

        Assert.Contains("exact 1.9000 %", text, StringComparison.Ordinal);
        Assert.Contains("exact 0.946240", text, StringComparison.Ordinal);
        Assert.Contains("the 95% interval", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Answers_from_the_simulation_when_there_is_no_exact_analysis()
    {
        var text = Write(report =>
        {
            report.WriteSimulation(Simulation, exact: null, threads: 1);
            report.WriteAnswers(TaskMachine.Definition, exact: null, Simulation);
        });

        Assert.DoesNotContain("exact", text, StringComparison.Ordinal);
        Assert.Contains("of paid games (simulated)", text, StringComparison.Ordinal);
        Assert.Contains("per € 1 game (simulated, RTP", text, StringComparison.Ordinal);
    }

    private static string Write(Action<ReportWriter> write)
    {
        using var output = new StringWriter();
        write(new ReportWriter(output));
        return output.ToString();
    }
}
