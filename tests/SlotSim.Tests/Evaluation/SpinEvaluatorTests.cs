using SlotSim.Core.Configuration;
using SlotSim.Core.Evaluation;

namespace SlotSim.Tests.Evaluation;

public sealed class SpinEvaluatorTests
{
    private static readonly SpinEvaluator Evaluator = new(TaskMachine.Definition);

    private static SpinOutcome Evaluate(string line) => Evaluator.Evaluate(TaskMachine.Line(line));

    [Theory]
    [InlineData("Ace Ace Ace", 50)]
    [InlineData("King King King", 25)]
    [InlineData("Queen Queen Queen", 15)]
    [InlineData("Jack Jack Jack", 8)]
    [InlineData("10 10 10", 8)]
    public void Three_of_a_kind_pays_the_pay_table(string line, int expectedWin)
    {
        Assert.Equal(new SpinOutcome(expectedWin, 0), Evaluate(line));
    }

    [Theory]
    [InlineData("Joker King King", 25)]
    [InlineData("King Joker King", 25)]
    [InlineData("King King Joker", 25)]
    [InlineData("Joker Joker Queen", 15)]
    [InlineData("Jack Joker Joker", 8)]
    [InlineData("Joker 10 Joker", 8)]
    public void Joker_substitutes_for_the_regular_symbol_on_the_line(string line, int expectedWin)
    {
        Assert.Equal(new SpinOutcome(expectedWin, 0), Evaluate(line));
    }

    [Fact]
    public void Three_jokers_pay_as_the_highest_symbol()
    {
        Assert.Equal(new SpinOutcome(50, 0), Evaluate("Joker Joker Joker"));
    }

    [Theory]
    [InlineData("Ace King Queen")]
    [InlineData("Ace Ace King")]
    [InlineData("Joker Ace King")]
    [InlineData("10 Jack 10")]
    public void Mixed_regular_symbols_do_not_pay(string line)
    {
        Assert.Equal(SpinOutcome.None, Evaluate(line));
    }

    [Theory]
    [InlineData("Star Star Star", 20)]
    [InlineData("Star Star Ace", 5)]
    [InlineData("Star Ace Star", 5)]
    [InlineData("Ace Star Star", 5)]
    [InlineData("Star Jack Star", 5)]
    public void Stars_award_free_games_in_any_position(string line, int expectedFreeGames)
    {
        Assert.Equal(new SpinOutcome(0, expectedFreeGames), Evaluate(line));
    }

    [Theory]
    [InlineData("Star Star Joker")]
    [InlineData("Joker Star Star")]
    public void Joker_does_not_substitute_for_a_star(string line)
    {
        Assert.Equal(new SpinOutcome(0, 5), Evaluate(line));
    }

    [Theory]
    [InlineData("Star Joker Joker")]
    [InlineData("Star Ace Ace")]
    [InlineData("Joker Ace Star")]
    [InlineData("King Star King")]
    public void A_single_star_pays_nothing_and_blocks_the_line_win(string line)
    {
        Assert.Equal(SpinOutcome.None, Evaluate(line));
    }

    [Theory]
    [InlineData(4, 8, 11, 50, 0)]   // Joker Joker Joker
    [InlineData(5, 3, 1, 50, 0)]    // Ace Ace Ace
    [InlineData(0, 4, 7, 25, 0)]    // King King King
    [InlineData(12, 10, 0, 0, 20)]  // Star Star Star
    [InlineData(12, 15, 3, 0, 5)]   // Star Star Jack
    [InlineData(0, 0, 0, 0, 0)]     // King 10 Star
    public void Evaluates_reel_stop_positions(int stop1, int stop2, int stop3, int expectedWin, int expectedFreeGames)
    {
        Assert.Equal(new SpinOutcome(expectedWin, expectedFreeGames), Evaluator.EvaluateStops([stop1, stop2, stop3]));
    }

    [Fact]
    public void Rejects_a_line_with_the_wrong_number_of_symbols()
    {
        Assert.Throws<ArgumentException>(() => Evaluator.Evaluate(TaskMachine.Line("Ace Ace")));
        Assert.Throws<ArgumentException>(() => Evaluator.EvaluateStops([0, 0, 0, 0]));
    }

    [Fact]
    public void Uses_the_highest_reached_scatter_pay_on_wider_machines()
    {
        var machine = MachineDefinitionLoader.FromJson("""
            {
              "bet": 1,
              "symbols": [ { "name": "A", "kind": "Regular" }, { "name": "S", "kind": "Scatter" } ],
              "reels": [ ["A", "S"], ["A", "S"], ["A", "S"], ["A", "S"], ["A", "S"] ],
              "linePays": { "A": 100 },
              "scatterPays": [ { "count": 3, "freeGames": 10 } ]
            }
            """);
        var evaluator = new SpinEvaluator(machine);

        Assert.Equal(new SpinOutcome(0, 0), evaluator.EvaluateStops([1, 1, 0, 0, 0]));
        Assert.Equal(new SpinOutcome(0, 10), evaluator.EvaluateStops([1, 1, 1, 0, 0]));
        Assert.Equal(new SpinOutcome(0, 10), evaluator.EvaluateStops([1, 1, 1, 1, 1]));
        Assert.Equal(new SpinOutcome(100, 0), evaluator.EvaluateStops([0, 0, 0, 0, 0]));
    }
}
