namespace SlotSim.Core.Model;

/// <summary>Free games awarded when at least <see cref="Count"/> scatters are on the payline.</summary>
public sealed record ScatterPay(int Count, int FreeGames);

/// <summary>
/// Line pays (a regular symbol on every reel, wilds included) and scatter pays (free games).
/// Amounts are whole currency units, so all accounting can stay in integers.
/// </summary>
public sealed class PayTable
{
    private readonly Dictionary<Symbol, int> _linePays;
    private readonly ScatterPay[] _scatterPays;

    public PayTable(IReadOnlyDictionary<Symbol, int> linePays, IEnumerable<ScatterPay> scatterPays)
    {
        ArgumentNullException.ThrowIfNull(linePays);
        ArgumentNullException.ThrowIfNull(scatterPays);

        _linePays = new Dictionary<Symbol, int>(linePays);
        _scatterPays = [.. scatterPays.OrderByDescending(p => p.Count)];
    }

    public IReadOnlyDictionary<Symbol, int> LinePays => _linePays;

    /// <summary>Scatter pays ordered from the highest count to the lowest.</summary>
    public IReadOnlyList<ScatterPay> ScatterPays => _scatterPays;

    /// <summary>Win for a full line of <paramref name="symbol"/>, or 0 if it does not pay.</summary>
    public int LinePayFor(Symbol symbol) => _linePays.GetValueOrDefault(symbol);

    /// <summary>
    /// Free games for <paramref name="scatterCount"/> scatters: the entry with the highest
    /// count that is still reached, or 0 if none is.
    /// </summary>
    public int FreeGamesFor(int scatterCount)
    {
        foreach (var pay in _scatterPays)
        {
            if (scatterCount >= pay.Count)
            {
                return pay.FreeGames;
            }
        }

        return 0;
    }
}
