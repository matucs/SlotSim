using System.Globalization;

namespace SlotSim.Cli;

/// <summary>Shows simulation progress on stderr, only when stderr is an interactive terminal.</summary>
internal static class ProgressPrinter
{
    private static readonly Lock Gate = new();
    private static bool _shown;

    public static IProgress<long>? Create(long totalGames)
    {
        if (Console.IsErrorRedirected)
        {
            return null;
        }

        var lastPercent = -1;
        return new Reporter(done =>
        {
            var percent = (int)(done * 100 / totalGames);
            lock (Gate)
            {
                if (percent <= lastPercent)
                {
                    return;
                }

                lastPercent = percent;
                _shown = true;
                Console.Error.Write(string.Create(CultureInfo.InvariantCulture, $"\rSimulating... {percent,3} %"));
            }
        });
    }

    public static void Clear()
    {
        lock (Gate)
        {
            if (_shown)
            {
                Console.Error.Write("\r" + new string(' ', 24) + "\r");
                _shown = false;
            }
        }
    }

    /// <summary>Reports on the calling thread (unlike <see cref="Progress{T}"/>, which posts to the thread pool).</summary>
    private sealed class Reporter(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }
}
