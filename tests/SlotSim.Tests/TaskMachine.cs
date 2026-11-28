using SlotSim.Core.Configuration;
using SlotSim.Core.Model;

namespace SlotSim.Tests;

/// <summary>The machine from the task, loaded once from config/machine.json.</summary>
internal static class TaskMachine
{
    public static MachineDefinition Definition { get; } =
        MachineDefinitionLoader.FromFile(Path.Combine(AppContext.BaseDirectory, "config", "machine.json"));

    public static Symbol Symbol(string name) => Definition.Symbols.Single(s => s.Name == name);

    /// <summary>Parses a line such as "King Joker King" into symbols.</summary>
    public static Symbol[] Line(string symbols) =>
        [.. symbols.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Symbol)];
}
