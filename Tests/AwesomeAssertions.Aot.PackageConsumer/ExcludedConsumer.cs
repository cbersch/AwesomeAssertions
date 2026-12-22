using AwesomeAssertions;

var rejected = 0;

CheckExcluded(() => new Value(1).Should().BeEquivalentTo(new Value(1)));
CheckExcluded(() => new Value(1).Should().BeEquivalentTo(new Value(1), options => options));
CheckExcluded(() => new Value(1).Should().NotBeEquivalentTo(new Value(2)));
CheckExcluded(() => new Value(1).Should().NotBeEquivalentTo(new Value(2), options => options));

var values = new[] { new Value(1) };
CheckExcluded(() => values.Should().AllBeEquivalentTo(new Value(1)));
CheckExcluded(() => values.Should().AllBeEquivalentTo(new Value(1), options => options));
CheckExcluded(() => values.Should().BeEquivalentTo(values));
CheckExcluded(() => values.Should().BeEquivalentTo(values, options => options));
CheckExcluded(() => values.Should().ContainEquivalentOf(new Value(1)));
CheckExcluded(() => values.Should().ContainEquivalentOf(new Value(1), options => options));
CheckExcluded(() => values.Should().NotBeEquivalentTo(new[] { new Value(1) }));
CheckExcluded(() => values.Should().NotBeEquivalentTo(new[] { new Value(1) }, options => options));
CheckExcluded(() => values.Should().NotContainEquivalentOf(new Value(2)));
CheckExcluded(() => values.Should().NotContainEquivalentOf(new Value(2), options => options));

var dictionary = new Dictionary<string, Value> { ["value"] = new Value(1) };
CheckExcluded(() => dictionary.Should().BeEquivalentTo(dictionary));
CheckExcluded(() => dictionary.Should().BeEquivalentTo(dictionary, options => options));

var comparable = new ComparableValue(1);
CheckExcluded(() => comparable.Should().BeEquivalentTo(new ComparableValue(1)));
CheckExcluded(() => comparable.Should().BeEquivalentTo(new ComparableValue(1), options => options));

CheckExcluded(() => new EventSource().Monitor());
CheckExcluded(() => new EventSource().Monitor(_ => { }));

if (rejected != 20)
{
    throw new InvalidOperationException($"Expected all 20 excluded paths to fail fast; observed {rejected}.");
}

Console.WriteLine("Excluded package paths fail fast.");

void CheckExcluded(Action action)
{
    try
    {
        action();
    }
    catch (PlatformNotSupportedException)
    {
        rejected++;
    }
}

sealed class Value(int number)
{
    public int Number { get; } = number;
}

sealed class ComparableValue : IComparable<ComparableValue>
{
    public ComparableValue(int number)
    {
        Number = number;
    }

    public int Number { get; }

    public int CompareTo(ComparableValue? other) => Number.CompareTo(other?.Number);
}

sealed class EventSource
{
    public event EventHandler? Changed;

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
