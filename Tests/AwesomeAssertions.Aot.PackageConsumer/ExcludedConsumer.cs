using AwesomeAssertions;

var rejected = 0;

try
{
    new Value(1).Should().BeEquivalentTo(new Value(1));
}
catch (PlatformNotSupportedException exception) when (
    exception.Message.Contains("Structural equivalency", StringComparison.Ordinal))
{
    rejected++;
}

try
{
    _ = new EventSource().Monitor();
}
catch (PlatformNotSupportedException exception) when (
    exception.Message.Contains("Event monitoring", StringComparison.Ordinal))
{
    rejected++;
}

if (rejected != 2)
{
    throw new InvalidOperationException($"Expected both excluded paths to fail fast; observed {rejected}.");
}

Console.WriteLine("Excluded package paths fail fast.");

sealed class Value(int number)
{
    public int Number { get; } = number;
}

sealed class EventSource
{
    public event EventHandler? Changed;

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
