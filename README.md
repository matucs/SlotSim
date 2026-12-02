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

## How I read the rules

The task leaves a few points open. These are the readings I implemented:

1. **One payline.** "20 symbols visible" describes the reel strips. The prize depends on the three symbols that are next to each other on the display, i.e. the symbol each reel stops on. Every one of the 20 × 20 × 20 = 8 000 stop combinations is equally likely.
2. **Line wins need three of a kind.** All three positions must show the same symbol, with Jokers standing in. There are no 2-of-a-kind line pays.
3. **Joker rules:**
   - A Joker substitutes for every symbol except Star.
   - If the line has at least one regular symbol, that symbol fixes what the Jokers stand for (King Joker King → 3 × King).
   - Only three Jokers leave a real choice. "Highest payout" then makes them 3 × Ace = € 50 (a 1-in-8 000 outcome, because each reel has exactly one Joker).
4. **Star rules:**
   - Stars count in any position.
   - A Joker never counts as a Star: Star Star Joker gives 5 free games, and Star Joker Joker gives nothing.
   - A single Star blocks the line win, because it cannot be part of a three-of-a-kind.
   - A spin therefore pays cash or free games, never both.
5. **Free games** use the same reels and pay table and cost nothing. They pay cash and can award further free games (+5 for two Stars, +20 for three) without any cap. All their winnings belong to the paid game that started the sequence.
6. **Question 1 counts paid games only.** It asks for the share of paid games whose own spin shows two or more Stars. Retriggers inside a sequence extend that sequence; they do not start a new one.
7. **Question 2 is the average total cash win of one paid game** (its own spin plus all of its free games), divided by the € 1 stake. This is the return to player (RTP).

## The mathematics

### Probability of starting free games

The number of Stars per reel is 1, 2 and 2 (out of 20), so each reel shows a Star with probability p₁ = 1/20, p₂ = p₃ = 1/10.

```
P(3 Stars)         = p₁·p₂·p₃                                  = 1/2000 = 0.0005
P(exactly 2 Stars) = p₁p₂(1−p₃) + p₁(1−p₂)p₃ + (1−p₁)p₂p₃     = 0.0045 + 0.0045 + 0.0095 = 0.0185
P(free games)      = 0.0185 + 0.0005                           = 0.019 = 1.9 %
```

### Cash win of one spin

Each reel holds 2 Aces, 3 Kings, 4/4/3 Queens, 5/4/4 Jacks and 4/4/5 Tens, plus one Joker. A three-of-a-kind of symbol S therefore has Π(count of S on reel i + 1) combinations. From each symbol except Ace we subtract the triple-Joker line, because it pays as Ace.

| Line | Combinations | Win | Combinations × win |
|---|---:|---:|---:|
| 3 × Ace | 3·3·3 = 27 | 50 | 1 350 |
| 3 × King | 4·4·4 − 1 = 63 | 25 | 1 575 |
| 3 × Queen | 5·5·4 − 1 = 99 | 15 | 1 485 |
| 3 × Jack | 6·5·5 − 1 = 149 | 8 | 1 192 |
| 3 × 10 | 5·5·6 − 1 = 149 | 8 | 1 192 |
| **Total** | 487 | | **6 794** |

```
c = E[cash win per spin]   = 6794 / 8000 = 3397/4000 = 0.84925
m = E[free games per spin] = 5 · 0.0185 + 20 · 0.0005 = 41/400 = 0.1025
```

### Including the free games

Every spin, paid or free, has the same distribution of cash win X and awarded free games K. Let T be the total cash a spin produces together with every free game it leads to. Each awarded free game starts the same process again, so

```
T = X + T₁ + … + T_K          (T_i independent copies of T, independent of X and K)
E[T] = E[X] + E[K]·E[T]   ⇒   E[T] = c / (1 − m)
```

This holds whenever m < 1, i.e. when free-game sequences end on average. Here:

```
E[T] = (3397/4000) / (359/400) = 3397/3590 ≈ 0.946240
```

The expected number of free games per paid game is m/(1−m) = 41/359 ≈ 0.1142.

The same argument gives the second moment, and from it the variance:

```
E[T²] = (E[X²] + 2·E[T]·E[XK] + (E[K²] − m)·E[T]²) / (1 − m)
σ(T)  ≈ 4.5063
```

The variance tells us how many simulated games a given precision needs. The 95% half-width is 1.96·σ/√n, so:

| Precision of the average win | Games needed |
|---|---:|
| ± 0.01 | ~780 thousand |
| ± 0.001 | ~78 million |
| ± 0.0001 | ~7.8 billion |

The `--precision` option uses exactly this formula.
