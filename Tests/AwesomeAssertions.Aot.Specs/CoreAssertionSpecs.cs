using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using AwesomeAssertions.Formatting;
using Xunit;

namespace AwesomeAssertions.Aot.Specs;

public class CoreAssertionSpecs
{
    [Fact]
    public void Primitive_assertions_can_pass()
    {
        42.Should().Be(42);
        "value".Should().Be("value");
        true.Should().BeTrue();
    }

    [Fact]
    public void Collection_assertions_can_pass()
    {
        int[] values = [1, 2, 3];

        values.Should().Contain(2);
        values.Should().HaveCount(3);
    }

    [Fact]
    public void Assertion_scope_can_complete_without_failures()
    {
        using var scope = new AssertionScope();

        42.Should().BeGreaterThan(0);
        "value".Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Failing_assertion_throws_an_exception()
    {
        var exception = Record.Exception(() => 1.Should().Be(2, "because {0}", "reason"));

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("Expected value to be 2 because reason, but found 1", assertionException.Message);
    }

    [Fact]
    public void Failing_assertion_in_scope_is_reported_when_scope_is_disposed()
    {
        var exception = Record.Exception(() =>
        {
            using var scope = new AssertionScope();
            1.Should().Be(2);
        });

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("to be 2, but found 1", assertionException.Message);
    }

    [Fact]
    public void Failing_assertion_uses_the_registered_formatter()
    {
        var exception = Record.Exception(() =>
        {
            using var scope = new AssertionScope();
            scope.FormattingOptions.AddFormatter(new SubjectFormatter());

            new Subject("actual").Should().Be(new Subject("expected"));
        });

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("formatted:actual", assertionException.Message);
        Assert.Contains("formatted:expected", assertionException.Message);
    }

    [Fact]
    public void Expected_exception_can_be_asserted_and_retrieved()
    {
        Action action = () => throw new InvalidOperationException("expected");

        var exception = action.Should().Throw<InvalidOperationException>().Which;

        Assert.Equal("expected", exception.Message);
    }

    [Fact]
    public async Task Expected_async_exception_can_be_asserted_and_retrieved()
    {
        Func<Task> action = () => Task.FromException(new InvalidOperationException("expected"));

        var exception = await action.Should().ThrowAsync<InvalidOperationException>();

        Assert.Equal("expected", exception.Which.Message);
    }

    [Fact]
    public void Missing_expected_exception_is_reported()
    {
        Action action = () => { };
        var exception = Record.Exception(() => action.Should().Throw<InvalidOperationException>());

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains(
            "Expected a <System.InvalidOperationException> to be thrown, but no exception was thrown",
            assertionException.Message);
    }

    [Fact]
    public void Null_failure_is_reported()
    {
        string subject = null;
        var exception = Record.Exception(() => subject.Should().NotBeNull());

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("not to be <null>", assertionException.Message);
    }

    [Fact]
    public void Collection_failure_is_reported()
    {
        int[] values = [1, 2];
        var exception = Record.Exception(() => values.Should().Contain(3));

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("contain 3", assertionException.Message);
        Assert.Contains("1", assertionException.Message);
        Assert.Contains("2", assertionException.Message);
    }

    [Fact]
    public void Assertion_scope_aggregates_multiple_failures()
    {
        var exception = Record.Exception(() =>
        {
            using var scope = new AssertionScope();
            1.Should().Be(2);
            2.Should().Be(3);
        });

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("to be 2", assertionException.Message);
        Assert.Contains("to be 3", assertionException.Message);
    }

    private sealed class Subject(string value)
    {
        public string Value { get; } = value;
    }

    private sealed class SubjectFormatter : IValueFormatter
    {
        public bool CanHandle(object value) => value is Subject;

        public void Format(
            object value,
            FormattedObjectGraph formattedGraph,
            FormattingContext context,
            FormatChild formatChild)
        {
            var subject = (Subject)value;
            formattedGraph.AddFragment($"formatted:{subject.Value}");
        }
    }
}
