using SlotSim.Core.Configuration;

var path = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "config", "machine.json");

try
{
    var machine = MachineDefinitionLoader.FromFile(path);

    Console.WriteLine($"Machine:      {machine.Name}");
    Console.WriteLine($"Bet:          {machine.Bet}");
    Console.WriteLine($"Reels:        {string.Join(" x ", machine.Reels.Select(r => r.Length))} stops");
    Console.WriteLine($"Combinations: {machine.CombinationCount:N0}");
    Console.WriteLine($"Wild:         {machine.Wild?.Name ?? "-"}");
    Console.WriteLine($"Scatter:      {machine.Scatter?.Name ?? "-"}");
    return 0;
}
catch (Exception ex) when (ex is InvalidMachineDefinitionException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
