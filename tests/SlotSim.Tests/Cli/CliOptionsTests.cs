using SlotSim.Cli;

namespace SlotSim.Tests.Cli;

public sealed class CliOptionsTests
{
    [Fact]
    public void Uses_defaults_without_arguments()
    {
        var options = CliOptions.Parse([]);

        Assert.Null(options.ConfigPath);
        Assert.Equal(100_000_000, options.Games);
        Assert.Equal(1UL, options.Seed);
        Assert.Equal(256, options.Batches);
        Assert.Equal(Environment.ProcessorCount, options.Threads);
        Assert.Null(options.Precision);
        Assert.False(options.SkipExact || options.ExactOnly || options.ShowHelp);
    }

    [Fact]
    public void Parses_every_option()
    {
        var options = CliOptions.Parse(["-c", "m.json", "-n", "5M", "-s", "42", "-t", "3", "-b", "64", "--skip-exact"]);

        Assert.Equal("m.json", options.ConfigPath);
        Assert.Equal(5_000_000, options.Games);
        Assert.Equal(42UL, options.Seed);
        Assert.Equal(3, options.Threads);
        Assert.Equal(64, options.Batches);
        Assert.True(options.SkipExact);
    }

    [Fact]
    public void Accepts_long_options_with_equals_sign()
    {
        var options = CliOptions.Parse(["--games=1e6", "--seed=7"]);

        Assert.Equal(1_000_000, options.Games);
        Assert.Equal(7UL, options.Seed);
        Assert.Equal(0.001, CliOptions.Parse(["--precision=0.001"]).Precision);
    }

    [Theory]
    [InlineData("1000000", 1_000_000)]
    [InlineData("1_000_000", 1_000_000)]
    [InlineData("1,000,000", 1_000_000)]
    [InlineData("1e6", 1_000_000)]
    [InlineData("1E9", 1_000_000_000)]
    [InlineData("250k", 250_000)]
    [InlineData("1M", 1_000_000)]
    [InlineData("2.5B", 2_500_000_000)]
    [InlineData("1T", 1_000_000_000_000)]
    public void Parses_human_friendly_counts(string text, long expected)
    {
        Assert.Equal(expected, CliOptions.ParseCount("--games", text));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData("abc")]
    [InlineData("5X")]
    [InlineData("")]
    public void Rejects_invalid_counts(string text)
    {
        Assert.Throws<CliUsageException>(() => CliOptions.ParseCount("--games", text));
    }

    [Fact]
    public void Random_seed_is_drawn_per_run()
    {
        var seeds = Enumerable.Range(0, 5).Select(_ => CliOptions.Parse(["--seed", "random"]).Seed).Distinct();

        Assert.True(seeds.Count() > 1);
    }

    [Theory]
    [InlineData("--unknown")]
    [InlineData("--games")]
    [InlineData("--seed", "-1")]
    [InlineData("--seed", "x")]
    [InlineData("--threads", "0")]
    [InlineData("--precision", "0")]
    [InlineData("--precision", "-0.1")]
    [InlineData("--skip-exact", "--exact-only")]
    [InlineData("--skip-exact", "--precision", "0.01")]
    [InlineData("--games", "10", "--precision", "0.01")]
    [InlineData("--exact-only", "--games", "10")]
    [InlineData("--exact-only", "--precision", "0.01")]
    public void Rejects_invalid_usage(params string[] args)
    {
        Assert.Throws<CliUsageException>(() => CliOptions.Parse(args));
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    public void Recognises_help(string arg)
    {
        Assert.True(CliOptions.Parse([arg]).ShowHelp);
    }
}
