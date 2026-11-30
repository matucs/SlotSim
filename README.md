# SlotSim

A C# tool that analyses the 3-reel slot machine from the task. It does this in two independent ways:

- an **exact analysis**, which enumerates every reel outcome and uses exact fractions;
- a **Monte Carlo simulation**, which plays the games one by one and reports 95% confidence intervals.

Both methods give the same answers, and the tests check that they agree.

## Answers

| Question | Exact | Simulated (10⁸ games, seed 1) |
|---|---|---|
| Percentage of paid games that start a free-game sequence | **1.9 %** (19/1000) | 1.8989 % ± 0.0027 % |
| Average payout of a € 1 game, including its free games | **€ 0.946240** (3397/3590, RTP 94.62 %) | € 0.946045 ± 0.000883 |

## Running it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run -c Release --project src/SlotSim.Cli          # exact analysis + 100M simulated games
dotnet run -c Release --project src/SlotSim.Cli -- --help
dotnet test
```

Useful options:

```bash
# Let the tool choose the number of games for a target precision (±0.0001 → ~7.8 billion games)
dotnet run -c Release --project src/SlotSim.Cli -- --precision 0.0001

# Different seed, fixed thread count, simulation only
dotnet run -c Release --project src/SlotSim.Cli -- --games 1B --seed 42 --threads 8 --skip-exact

# Another machine definition
dotnet run -c Release --project src/SlotSim.Cli -- --config path/to/machine.json
```

Sample output (AMD Ryzen AI 9 HX 370, 24 threads):

```text
Machine: 3-reel machine from the task definition
  Reels                               20 x 20 x 20 = 8,000 combinations
  Bet per game                        1
  Wild / scatter                      Joker / Star

Exact analysis (343 weighted symbol combinations)
  Free games started per game         19/1000 = 1.9000 %
  Average win per game                3397/3590 = 0.946240
  Return to player                    94.6240 %
  Cash win per spin  c                3397/4000 = 0.849250
  Free games per spin  m              41/400 = 0.102500
  Free games per game  m/(1-m)        41/359 = 0.114206
  Spins with a cash win               6.0875 %
  Standard deviation per game         4.5063

Simulation (100,000,000 games, seed 1, 256 batches, 24 threads)
  Free games started per game         1.8989 % ± 0.0027 %   exact 1.9000 %, inside the 95% interval
  Average win per game                0.946045 ± 0.000883   exact 0.946240, inside the 95% interval
  Return to player                    94.6045 % ± 0.0883 %
  Free games per game                 0.114149
  Games with a cash win               6.6632 %
  Standard deviation per game         4.5059
  Total bet / total win               100,000,000 / 94,604,543 (free games: 9,673,162)
  Biggest win in one game             214
  Longest free-game sequence          75 games
  Spins played                        111,414,935 (11,414,935 free, 216,929 retriggers)
  Time                                0.61 s (183.9 M spins/s)

Answers
  1. A free-game sequence starts in 1.90 % of paid games (exactly 19/1000).
  2. The machine pays on average € 0.9462 per € 1 game (exactly 3397/3590, RTP 94.62 %).
```

The simulation output depends only on the seed, the number of batches and the number of games. The thread count does not change it, so another machine reproduces these numbers exactly. Only the timing line will differ.
