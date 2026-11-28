namespace SlotSim.Core.Configuration;

/// <summary>Thrown when a machine definition is malformed; lists every problem found.</summary>
public sealed class InvalidMachineDefinitionException : Exception
{
    public InvalidMachineDefinitionException(IReadOnlyList<string> errors)
        : base("Invalid machine definition:" + Environment.NewLine + string.Join(Environment.NewLine, errors.Select(e => "  - " + e)))
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }
}
