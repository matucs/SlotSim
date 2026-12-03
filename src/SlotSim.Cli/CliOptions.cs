using System.Globalization;
using System.Security.Cryptography;

namespace SlotSim.Cli;

/// <summary>Thrown for invalid command-line usage; the message is shown to the user.</summary>
internal sealed class CliUsageException(string message) : Exception(message);

internal sealed record CliOptions
{
    public const string Usage = """
        Usage: slotsim [options]

        Analyses a slot machine exactly and by Monte Carlo simulation, and answers:
          1. In what percentage of paid games does a free-game sequence start?
          2. How much does the machine pay on average per game?

        Options:
          -c, --config <path>       Machine definition (default: config/machine.json next to the executable)
          -n, --games <count>       Paid games to simulate (default: 100M). Accepts 1000000, 1_000_000, 1e6, 1M, 2.5B
          -s, --seed <number>       Random seed, or "random" (default: 1). The seed used is always printed
          -t, --threads <count>     Worker threads (default: number of processors)
          -b, --batches <count>     Independent random streams; results depend on seed and batches only (default: 256)
          -p, --precision <value>   Choose the number of games so the 95% interval of the average win is ±value,
                                    using the exact standard deviation (overrides --games)
              --skip-exact          Simulation only (e.g. for machines too large to enumerate)
              --exact-only          Exact analysis only
          -h, --help                Show this help
        """;

    public string? ConfigPath { get; init; }

    public long Games { get; init; } = 100_000_000;

    public ulong Seed { get; init; } = 1;

    public int Threads { get; init; } = Environment.ProcessorCount;

    public int Batches { get; init; } = 256;

    public double? Precision { get; init; }

    public bool SkipExact { get; init; }

    public bool ExactOnly { get; init; }

    public bool ShowHelp { get; init; }

    public static CliOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var options = new CliOptions();
        var gamesGiven = false;

        for (var i = 0; i < args.Count; i++)
        {
            var (name, inlineValue) = Split(args[i]);
            string Value() => inlineValue ?? (i + 1 < args.Count ? args[++i] : throw new CliUsageException($"Option {name} needs a value."));

            options = name switch
            {
                "-h" or "--help" => options with { ShowHelp = true },
                "-c" or "--config" => options with { ConfigPath = Value() },
                "-n" or "--games" => options with { Games = ParseCount(name, Value()) },
                "-s" or "--seed" => options with { Seed = ParseSeed(Value()) },
                "-t" or "--threads" => options with { Threads = (int)ParsePositive(name, Value(), int.MaxValue) },
                "-b" or "--batches" => options with { Batches = (int)ParsePositive(name, Value(), int.MaxValue) },
                "-p" or "--precision" => options with { Precision = ParsePrecision(Value()) },
                "--skip-exact" => options with { SkipExact = true },
                "--exact-only" => options with { ExactOnly = true },
                _ => throw new CliUsageException($"Unknown option '{args[i]}'. Use --help to see the options."),
            };

            gamesGiven |= name is "-n" or "--games";
        }

        if (options.SkipExact && options.ExactOnly)
        {
            throw new CliUsageException("--skip-exact and --exact-only cannot be combined.");
        }

        if (options.Precision is not null && options.SkipExact)
        {
            throw new CliUsageException("--precision needs the exact standard deviation, so it cannot be combined with --skip-exact.");
        }

        if (options.ExactOnly && (gamesGiven || options.Precision is not null))
        {
            throw new CliUsageException("--games and --precision set the size of the simulation, so they cannot be combined with --exact-only.");
        }

        if (options.Precision is not null && gamesGiven)
        {
            throw new CliUsageException("Use either --games or --precision, not both.");
        }

        return options;
    }

    /// <summary>Parses counts such as 1000000, 1_000_000, 1,000,000, 1e6, 1M, 2.5B.</summary>
    internal static long ParseCount(string option, string text)
    {
        var s = text.Replace("_", "", StringComparison.Ordinal).Replace(",", "", StringComparison.Ordinal).Trim();
        var multiplier = 1d;

        if (s.Length > 0 && char.IsLetter(s[^1]) && s[^1] is not ('e' or 'E'))
        {
            multiplier = char.ToUpperInvariant(s[^1]) switch
            {
                'K' => 1e3,
                'M' => 1e6,
                'B' or 'G' => 1e9,
                'T' => 1e12,
                _ => throw new CliUsageException($"Invalid value '{text}' for {option}."),
            };
            s = s[..^1];
        }

        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new CliUsageException($"Invalid value '{text}' for {option}.");
        }

        var count = value * multiplier;
        if (count < 1 || count > long.MaxValue || count != Math.Floor(count))
        {
            throw new CliUsageException($"{option} must be a positive whole number, got '{text}'.");
        }

        return (long)count;
    }

    private static long ParsePositive(string option, string text, long max)
    {
        var value = ParseCount(option, text);
        return value <= max ? value : throw new CliUsageException($"{option} must be at most {max}, got '{text}'.");
    }

    private static ulong ParseSeed(string text)
    {
        if (text.Equals("random", StringComparison.OrdinalIgnoreCase))
        {
            return BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)));
        }

        return ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seed)
            ? seed
            : throw new CliUsageException($"Invalid seed '{text}': use a non-negative integer or \"random\".");
    }

    private static double ParsePrecision(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value > 0 && double.IsFinite(value)
            ? value
            : throw new CliUsageException($"Invalid precision '{text}': use a positive number such as 0.001.");

    private static (string Name, string? Value) Split(string arg)
    {
        var eq = arg.IndexOf('=', StringComparison.Ordinal);
        return arg.StartsWith("--", StringComparison.Ordinal) && eq > 0 ? (arg[..eq], arg[(eq + 1)..]) : (arg, null);
    }
}
