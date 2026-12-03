using SlotSim.Core.Configuration;

namespace SlotSim.Tests.Configuration;

public sealed class MachineDefinitionLoaderTests
{
    private const string ValidSymbols = """
        [ { "name": "A", "kind": "Regular" },
          { "name": "W", "kind": "Wild" },
          { "name": "S", "kind": "Scatter" } ]
        """;

    private static string Json(
        string symbols = ValidSymbols,
        string reels = """[ ["A", "W"], ["A", "S"] ]""",
        string linePays = """{ "A": 10 }""",
        string scatterPays = """[ { "count": 2, "freeGames": 3 } ]""",
        int bet = 1) => $$"""
        {
          "name": "test",
          "bet": {{bet}},
          "symbols": {{symbols}},
          "reels": {{reels}},
          "linePays": {{linePays}},
          "scatterPays": {{scatterPays}}
        }
        """;

    [Fact]
    public void Loads_a_valid_definition()
    {
        var machine = MachineDefinitionLoader.FromJson(Json());

        Assert.Equal(2, machine.Reels.Count);
        Assert.Equal(4, machine.CombinationCount);
        Assert.Equal("W", machine.Wild?.Name);
        Assert.Equal("S", machine.Scatter?.Name);
        Assert.Equal(3, machine.PayTable.FreeGamesFor(2));
    }

    [Fact]
    public void Symbol_ids_are_their_index()
    {
        var machine = MachineDefinitionLoader.FromJson(Json());

        Assert.Equal([0, 1, 2], machine.Symbols.Select(s => s.Id));
    }

    [Theory]
    [MemberData(nameof(InvalidDefinitions))]
    public void Rejects_invalid_definitions(string json, string expectedError)
    {
        var ex = Assert.Throws<InvalidMachineDefinitionException>(() => MachineDefinitionLoader.FromJson(json));

        Assert.Contains(ex.Errors, e => e.Contains(expectedError, StringComparison.Ordinal));
    }

    public static TheoryData<string, string> InvalidDefinitions() => new()
    {
        { "{ not json", "Invalid JSON" },
        { Json(bet: 0), "Bet must be positive" },
        { Json(symbols: "[]", reels: "[]", linePays: "{}", scatterPays: "[]"), "At least one symbol" },
        { Json(symbols: """[ { "name": "A", "kind": "Regular" }, { "name": "A", "kind": "Regular" } ]""", scatterPays: "[]", reels: """[["A"]]"""), "defined more than once" },
        { Json(symbols: """[ { "name": "A", "kind": "Regular" }, { "name": "W1", "kind": "Wild" }, { "name": "W2", "kind": "Wild" } ]""", reels: """[["A"]]""", scatterPays: "[]"), "At most one Wild" },
        { Json(reels: "[]"), "At least one reel" },
        { Json(reels: """[ ["A"], [] ]"""), "Reel 2 has no stops" },
        { Json(reels: """[ ["A", "X"] ]"""), "undefined symbol(s): X" },
        { Json(linePays: """{ "X": 5 }"""), "undefined symbol 'X'" },
        { Json(linePays: """{ "W": 5 }"""), "only regular symbols pay" },
        { Json(linePays: """{ "A": 0 }"""), "must be positive" },
        { Json(scatterPays: """[ { "count": 3, "freeGames": 1 } ]"""), "between 1 and 2" },
        { Json(scatterPays: """[ { "count": 2, "freeGames": 0 } ]"""), "at least one free game" },
        { Json(scatterPays: """[ { "count": 2, "freeGames": 1 }, { "count": 2, "freeGames": 4 } ]"""), "defined more than once" },
        { Json(symbols: """[ { "name": "A", "kind": "Regular" } ]""", reels: """[["A"]]"""), "no Scatter symbol" },
        { Json(symbols: ValidSymbols.Replace(" ]", ", null ]", StringComparison.Ordinal)), "Symbol names must not be empty" },
        { Json(reels: """[ ["A", null], ["A", "S"] ]"""), "undefined symbol(s): null" },
        { Json(scatterPays: "[ null ]"), "Scatter pay entries must not be null" },
    };

    [Fact]
    public void Reports_all_problems_at_once()
    {
        var ex = Assert.Throws<InvalidMachineDefinitionException>(
            () => MachineDefinitionLoader.FromJson(Json(bet: -1, reels: """[ ["A", "X"], ["A"] ]""")));

        Assert.Equal(2, ex.Errors.Count);
    }
}
