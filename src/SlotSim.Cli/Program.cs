using System.Globalization;
using SlotSim.Cli;
using SlotSim.Core.Analysis;
using SlotSim.Core.Configuration;
using SlotSim.Core.Simulation;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

CliOptions options;
try
{
    options = CliOptions.Parse(args);
}
catch (CliUsageException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

if (options.ShowHelp)
{
    Console.WriteLine(CliOptions.Usage);
    return 0;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

try
{
    var path = options.ConfigPath ?? Path.Combine(AppContext.BaseDirectory, "config", "machine.json");
    var machine = MachineDefinitionLoader.FromFile(path);
    var report = new ReportWriter(Console.Out);
    report.WriteMachine(machine);

    ExactAnalysis? exact = null;
    if (!options.SkipExact)
    {
        exact = ExactCalculator.Analyze(machine);
        report.WriteExact(exact);
    }

    SimulationResult? simulation = null;
    if (!options.ExactOnly)
    {
        var games = options.Precision is { } precision
            ? SimulationResult.RequiredGames(exact!.StandardDeviationPerBaseGame, precision)
            : options.Games;

        var simulationOptions = new SimulationOptions
        {
            Games = games,
            Seed = options.Seed,
            Batches = options.Batches,
            MaxDegreeOfParallelism = options.Threads,
        };

        simulation = MonteCarloSimulator.Run(machine, simulationOptions, ProgressPrinter.Create(games), cancellation.Token);
        ProgressPrinter.Clear();
        report.WriteSimulation(simulation, exact, options.Threads);
    }

    report.WriteAnswers(machine, exact, simulation);
    return 0;
}
catch (OperationCanceledException)
{
    ProgressPrinter.Clear();
    Console.Error.WriteLine("Cancelled.");
    return 130;
}
catch (Exception ex) when (ex is InvalidMachineDefinitionException or InvalidOperationException or IOException or UnauthorizedAccessException)
{
    ProgressPrinter.Clear();
    Console.Error.WriteLine(ex.Message);
    return 1;
}
