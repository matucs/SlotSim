namespace SlotSim.Core.Model;

/// <summary>
/// Everything that defines a machine: symbols, reel strips, bet and pay table.
/// Instances are built and validated by <see cref="Configuration.MachineDefinitionLoader"/>.
/// </summary>
public sealed class MachineDefinition
{
    public MachineDefinition(
        string name,
        int bet,
        IReadOnlyList<Symbol> symbols,
        IReadOnlyList<Reel> reels,
        PayTable payTable)
    {
        Name = name;
        Bet = bet;
        Symbols = symbols;
        Reels = reels;
        PayTable = payTable;
        Wild = symbols.SingleOrDefault(s => s.Kind == SymbolKind.Wild);
        Scatter = symbols.SingleOrDefault(s => s.Kind == SymbolKind.Scatter);
    }

    public string Name { get; }

    /// <summary>Cost of one paid (base) game.</summary>
    public int Bet { get; }

    public IReadOnlyList<Symbol> Symbols { get; }

    public IReadOnlyList<Reel> Reels { get; }

    public PayTable PayTable { get; }

    public Symbol? Wild { get; }

    public Symbol? Scatter { get; }

    /// <summary>Number of equally likely reel stop combinations.</summary>
    public long CombinationCount => Reels.Aggregate(1L, (product, reel) => product * reel.Length);
}
