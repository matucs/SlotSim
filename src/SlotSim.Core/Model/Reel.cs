namespace SlotSim.Core.Model;

/// <summary>
/// The strip of a single reel. Every stop position is equally likely, so the
/// probability of a symbol is its number of occurrences divided by <see cref="Length"/>.
/// </summary>
public sealed class Reel
{
    private readonly Symbol[] _stops;

    public Reel(IEnumerable<Symbol> stops)
    {
        ArgumentNullException.ThrowIfNull(stops);
        _stops = [.. stops];

        if (_stops.Length == 0)
        {
            throw new ArgumentException("A reel needs at least one stop.", nameof(stops));
        }
    }

    public int Length => _stops.Length;

    public IReadOnlyList<Symbol> Stops => _stops;

    public Symbol this[int position] => _stops[position];

    /// <summary>Number of stops showing <paramref name="symbol"/>.</summary>
    public int CountOf(Symbol symbol) => _stops.Count(s => s == symbol);
}
