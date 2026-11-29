namespace SlotSim.Core.Simulation;

/// <summary>A symmetric confidence interval: <see cref="Estimate"/> ± <see cref="HalfWidth"/>.</summary>
public readonly record struct ConfidenceInterval(double Estimate, double HalfWidth)
{
    /// <summary>Two-sided 95% quantile of the standard normal distribution.</summary>
    public const double Z95 = 1.959963984540054;

    public double Lower => Estimate - HalfWidth;

    public double Upper => Estimate + HalfWidth;

    /// <summary>
    /// 95% interval from the normal approximation, which holds for a mean over many
    /// independent games by the central limit theorem.
    /// </summary>
    public static ConfidenceInterval Normal95(double estimate, double standardError) =>
        new(estimate, Z95 * standardError);

    public bool Contains(double value) => value >= Lower && value <= Upper;
}
