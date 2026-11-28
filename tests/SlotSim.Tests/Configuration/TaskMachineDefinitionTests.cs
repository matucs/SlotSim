using SlotSim.Core.Configuration;
using SlotSim.Core.Model;

namespace SlotSim.Tests.Configuration;

/// <summary>Checks that config/machine.json matches the machine described in the task.</summary>
public sealed class TaskMachineDefinitionTests
{
    private static readonly MachineDefinition Machine =
        MachineDefinitionLoader.FromFile(Path.Combine(AppContext.BaseDirectory, "config", "machine.json"));

    private static Symbol S(string name) => Machine.Symbols.Single(s => s.Name == name);

    [Fact]
    public void Has_three_reels_of_twenty_stops()
    {
        Assert.Equal(3, Machine.Reels.Count);
        Assert.All(Machine.Reels, reel => Assert.Equal(20, reel.Length));
        Assert.Equal(8000, Machine.CombinationCount);
        Assert.Equal(1, Machine.Bet);
    }

    [Fact]
    public void Joker_is_the_wild_and_Star_is_the_scatter()
    {
        Assert.Equal("Joker", Machine.Wild?.Name);
        Assert.Equal("Star", Machine.Scatter?.Name);
    }

    [Theory]
    [InlineData(0, 0, "King")]
    [InlineData(0, 4, "Joker")]
    [InlineData(0, 12, "Star")]
    [InlineData(0, 19, "Queen")]
    [InlineData(1, 0, "10")]
    [InlineData(1, 8, "Joker")]
    [InlineData(1, 15, "Star")]
    [InlineData(2, 0, "Star")]
    [InlineData(2, 11, "Joker")]
    [InlineData(2, 19, "10")]
    public void Reel_strips_match_the_task_layout(int reel, int position, string expected)
    {
        Assert.Equal(expected, Machine.Reels[reel][position].Name);
    }

    [Theory]
    [InlineData("Joker", 1, 1, 1)]
    [InlineData("Star", 1, 2, 2)]
    [InlineData("Ace", 2, 2, 2)]
    [InlineData("King", 3, 3, 3)]
    [InlineData("Queen", 4, 4, 3)]
    [InlineData("Jack", 5, 4, 4)]
    [InlineData("10", 4, 4, 5)]
    public void Symbol_counts_per_reel_match_the_task_layout(string symbol, int reel1, int reel2, int reel3)
    {
        Assert.Equal([reel1, reel2, reel3], Machine.Reels.Select(r => r.CountOf(S(symbol))));
    }

    [Theory]
    [InlineData("Ace", 50)]
    [InlineData("King", 25)]
    [InlineData("Queen", 15)]
    [InlineData("Jack", 8)]
    [InlineData("10", 8)]
    [InlineData("Joker", 0)]
    [InlineData("Star", 0)]
    public void Line_pays_match_the_pay_table(string symbol, int expectedWin)
    {
        Assert.Equal(expectedWin, Machine.PayTable.LinePayFor(S(symbol)));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 5)]
    [InlineData(3, 20)]
    public void Scatter_pays_match_the_pay_table(int scatterCount, int expectedFreeGames)
    {
        Assert.Equal(expectedFreeGames, Machine.PayTable.FreeGamesFor(scatterCount));
    }
}
