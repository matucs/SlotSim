using System.Text.Json;
using System.Text.Json.Serialization;
using SlotSim.Core.Model;

namespace SlotSim.Core.Configuration;

/// <summary>
/// Reads a machine definition from JSON and validates it, so the rest of the code
/// can rely on a consistent model (every reel symbol is defined, pays reference
/// symbols of the right kind, at most one wild and one scatter, ...).
/// </summary>
public static class MachineDefinitionLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static MachineDefinition FromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return FromJson(File.ReadAllText(path));
    }

    public static MachineDefinition FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        MachineDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<MachineDto>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidMachineDefinitionException([$"Invalid JSON: {ex.Message}"]);
        }

        if (dto is null)
        {
            throw new InvalidMachineDefinitionException(["The definition is empty."]);
        }

        return Build(dto);
    }

    private static MachineDefinition Build(MachineDto dto)
    {
        var errors = new List<string>();

        if (dto.Bet <= 0)
        {
            errors.Add($"Bet must be positive, got {dto.Bet}.");
        }

        var symbols = BuildSymbols(dto.Symbols ?? [], errors);
        var byName = symbols
            .GroupBy(s => s.Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var reels = BuildReels(dto.Reels ?? [], byName, errors);
        var payTable = BuildPayTable(dto, byName, dto.Reels?.Count ?? 0, errors);

        if (errors.Count > 0)
        {
            throw new InvalidMachineDefinitionException(errors);
        }

        return new MachineDefinition(dto.Name ?? "Unnamed machine", dto.Bet, symbols, reels, payTable);
    }

    private static List<Symbol> BuildSymbols(List<SymbolDto> dtos, List<string> errors)
    {
        if (dtos.Count == 0)
        {
            errors.Add("At least one symbol must be defined.");
        }

        var symbols = new List<Symbol>(dtos.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var dto in dtos)
        {
            if (dto is null || string.IsNullOrWhiteSpace(dto.Name))
            {
                errors.Add("Symbol names must not be empty.");
                continue;
            }

            if (!seen.Add(dto.Name))
            {
                errors.Add($"Symbol '{dto.Name}' is defined more than once.");
                continue;
            }

            symbols.Add(new Symbol(symbols.Count, dto.Name, dto.Kind));
        }

        foreach (var kind in new[] { SymbolKind.Wild, SymbolKind.Scatter })
        {
            if (symbols.Count(s => s.Kind == kind) > 1)
            {
                errors.Add($"At most one {kind} symbol is supported.");
            }
        }

        return symbols;
    }

    private static List<Reel> BuildReels(
        List<List<string>> dtos,
        Dictionary<string, Symbol> byName,
        List<string> errors)
    {
        if (dtos.Count == 0)
        {
            errors.Add("At least one reel must be defined.");
        }

        var reels = new List<Reel>(dtos.Count);

        for (var i = 0; i < dtos.Count; i++)
        {
            var names = dtos[i] ?? [];
            if (names.Count == 0)
            {
                errors.Add($"Reel {i + 1} has no stops.");
                continue;
            }

            var unknown = names.Where(n => n is null || !byName.ContainsKey(n)).Select(n => n ?? "null").Distinct().ToList();
            if (unknown.Count > 0)
            {
                errors.Add($"Reel {i + 1} uses undefined symbol(s): {string.Join(", ", unknown)}.");
                continue;
            }

            reels.Add(new Reel(names.Select(n => byName[n])));
        }

        return reels;
    }

    private static PayTable BuildPayTable(
        MachineDto dto,
        Dictionary<string, Symbol> byName,
        int reelCount,
        List<string> errors)
    {
        var linePays = new Dictionary<Symbol, int>();
        foreach (var (name, win) in dto.LinePays ?? [])
        {
            if (!byName.TryGetValue(name, out var symbol))
            {
                errors.Add($"Line pay references undefined symbol '{name}'.");
            }
            else if (symbol.Kind != SymbolKind.Regular)
            {
                errors.Add($"Line pay for '{name}' is not allowed: only regular symbols pay on the line.");
            }
            else if (win <= 0)
            {
                errors.Add($"Line pay for '{name}' must be positive, got {win}.");
            }
            else
            {
                linePays[symbol] = win;
            }
        }

        var scatterDtos = dto.ScatterPays ?? [];
        if (scatterDtos.Count > 0 && !byName.Values.Any(s => s.Kind == SymbolKind.Scatter))
        {
            errors.Add("Scatter pays are defined but there is no Scatter symbol.");
        }

        var scatterPays = new List<ScatterPay>();
        foreach (var pay in scatterDtos)
        {
            if (pay is null)
            {
                errors.Add("Scatter pay entries must not be null.");
            }
            else if (pay.Count < 1 || pay.Count > reelCount)
            {
                errors.Add($"Scatter pay count must be between 1 and {reelCount}, got {pay.Count}.");
            }
            else if (pay.FreeGames <= 0)
            {
                errors.Add($"Scatter pay for {pay.Count} scatter(s) must award at least one free game.");
            }
            else if (scatterPays.Any(p => p.Count == pay.Count))
            {
                errors.Add($"Scatter pay for {pay.Count} scatter(s) is defined more than once.");
            }
            else
            {
                scatterPays.Add(new ScatterPay(pay.Count, pay.FreeGames));
            }
        }

        return new PayTable(linePays, scatterPays);
    }

    private sealed record MachineDto(
        string? Name,
        int Bet,
        List<SymbolDto>? Symbols,
        List<List<string>>? Reels,
        Dictionary<string, int>? LinePays,
        List<ScatterPayDto>? ScatterPays);

    private sealed record SymbolDto(string? Name, SymbolKind Kind);

    private sealed record ScatterPayDto(int Count, int FreeGames);
}
