namespace SlotSim.Core.Model;

/// <summary>How a symbol takes part in win evaluation.</summary>
public enum SymbolKind
{
    /// <summary>Pays when it fills the whole payline (wilds may stand in for it).</summary>
    Regular,

    /// <summary>Substitutes for any regular symbol (the task's "Joker").</summary>
    Wild,

    /// <summary>Pays by count anywhere on the payline and is never substituted (the task's "Star").</summary>
    Scatter,
}

/// <summary>A reel symbol. <see cref="Id"/> is its index in <see cref="MachineDefinition.Symbols"/>.</summary>
public sealed record Symbol(int Id, string Name, SymbolKind Kind)
{
    public override string ToString() => Name;
}
