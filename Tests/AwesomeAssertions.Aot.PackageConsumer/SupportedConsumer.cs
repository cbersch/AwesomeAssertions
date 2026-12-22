using AwesomeAssertions;
using AwesomeAssertions.Configuration;
using AwesomeAssertions.Execution;
using AwesomeAssertions.Formatting;

AssertionEngine.Configuration.Equivalency.Modify(options => options.WithoutStrictOrdering());
42.Should().Be(42);
new[] { 1, 2, 3 }.Should().Contain(2);

try
{
    using var scope = new AssertionScope();
    scope.FormattingOptions.AddFormatter(new SubjectFormatter());
    new Subject("actual").Should().Be(new Subject("expected"));
}
catch (AssertionFailedException exception) when (
    exception.Message.Contains("formatted:actual", StringComparison.Ordinal)
    && exception.Message.Contains("formatted:expected", StringComparison.Ordinal))
{
    Console.WriteLine("Supported package consumer passed.");
    return;
}

throw new InvalidOperationException("The explicit formatter was not used for the failing assertion.");

sealed class Subject(string value)
{
    public string Value { get; } = value;
}

sealed class SubjectFormatter : IValueFormatter
{
    public bool CanHandle(object value) => value is Subject;

    public void Format(
        object value,
        FormattedObjectGraph formattedGraph,
        FormattingContext context,
        FormatChild formatChild)
    {
        formattedGraph.AddFragment("formatted:" + ((Subject)value).Value);
    }
}
