using SlotSim.Core.Model;

namespace SlotSim.Core.Evaluation;

/// <summary>
/// Applies the pay table to the symbols on the payline (one symbol per reel).
/// </summary>
/// <remarks>
/// Rules:
/// <list type="bullet">
/// <item>A line win needs every position to show the same regular symbol or the wild.</item>
/// <item>The wild substitutes for any regular symbol but never for the scatter, so a scatter
/// anywhere on the line rules out a line win.</item>
/// <item>As soon as one regular symbol is on the line, it fixes what the wilds stand for.
/// Only an all-wild line leaves a choice, and then the wilds take the highest paying symbol.</item>
/// <item>Scatters pay by count regardless of position.</item>
/// </list>
/// Evaluation works on symbol ids and does not allocate, because the simulator calls it
/// once per spin.
/// </remarks>
public sealed class SpinEvaluator
{
    private readonly SymbolKind[] _kindById;
    private readonly int[] _linePayById;
    private readonly int[] _freeGamesByScatterCount;
    private readonly int[][] _reelSymbolIds;
    private readonly int _allWildLinePay;

    public SpinEvaluator(MachineDefinition machine)
    {
        ArgumentNullException.ThrowIfNull(machine);

        Machine = machine;
        _kindById = [.. machine.Symbols.Select(s => s.Kind)];
        _linePayById = [.. machine.Symbols.Select(machine.PayTable.LinePayFor)];
        _allWildLinePay = _linePayById.DefaultIfEmpty(0).Max();
        _reelSymbolIds = [.. machine.Reels.Select(r => r.Stops.Select(s => s.Id).ToArray())];
        _freeGamesByScatterCount = [.. Enumerable.Range(0, machine.Reels.Count + 1).Select(machine.PayTable.FreeGamesFor)];
    }

    public MachineDefinition Machine { get; }

    /// <summary>Evaluates the line shown when reel <c>i</c> stops at <c>stops[i]</c>.</summary>
    public SpinOutcome EvaluateStops(ReadOnlySpan<int> stops)
    {
        CheckLength(stops.Length);

        Span<int> line = stackalloc int[stops.Length];
        for (var i = 0; i < stops.Length; i++)
        {
            line[i] = _reelSymbolIds[i][stops[i]];
        }

        return EvaluateSymbolIds(line);
    }

    /// <summary>Evaluates a line given as symbols, one per reel.</summary>
    public SpinOutcome Evaluate(IReadOnlyList<Symbol> line)
    {
        ArgumentNullException.ThrowIfNull(line);
        CheckLength(line.Count);

        Span<int> ids = stackalloc int[line.Count];
        for (var i = 0; i < line.Count; i++)
        {
            ids[i] = line[i].Id;
        }

        return EvaluateSymbolIds(ids);
    }

    /// <summary>Evaluates a line given as symbol ids, one per reel.</summary>
    public SpinOutcome EvaluateSymbolIds(ReadOnlySpan<int> line)
    {
        CheckLength(line.Length);

        var scatters = 0;
        var regular = -1;
        var mixed = false;

        foreach (var id in line)
        {
            switch (_kindById[id])
            {
                case SymbolKind.Scatter:
                    scatters++;
                    break;
                case SymbolKind.Wild:
                    break;
                default:
                    if (regular < 0)
                    {
                        regular = id;
                    }
                    else if (regular != id)
                    {
                        mixed = true;
                    }

                    break;
            }
        }

        var win = scatters > 0 || mixed ? 0
            : regular < 0 ? _allWildLinePay
            : _linePayById[regular];

        return new SpinOutcome(win, _freeGamesByScatterCount[scatters]);
    }

    private void CheckLength(int length)
    {
        if (length != _reelSymbolIds.Length)
        {
            throw new ArgumentException($"Expected {_reelSymbolIds.Length} symbols (one per reel), got {length}.");
        }
    }
}
