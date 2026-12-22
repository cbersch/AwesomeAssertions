using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Configuration;
using AwesomeAssertions.Equivalency;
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
    public void String_numeric_and_nullable_boolean_assertions_can_pass()
    {
        "AwesomeAssertions".Should().StartWith("Awesome").And.EndWith("Assertions");
        42.Should().BeGreaterThan(0);

        bool? enabled = true;
        enabled.Should().BeTrue();
    }

    [Fact]
    public void Dictionary_assertions_can_pass()
    {
        var values = new Dictionary<string, int> { ["answer"] = 42 };

        values.Should().ContainKey("answer").WhoseValue.Should().Be(42);
        values.Should().ContainValue(42);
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
            scope.FormattingOptions.AddFormatter(new SubjectFormatter("explicit"));

            new Subject("actual").Should().Be(new Subject("expected"));
        });

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("formatted:explicit:actual", assertionException.Message);
        Assert.Contains("formatted:explicit:expected", assertionException.Message);
    }

    [Fact]
    public void Failing_assertion_uses_a_globally_registered_formatter()
    {
        var formatter = new SubjectFormatter("global");
        Formatter.AddFormatter(formatter);

        try
        {
            var exception = Record.Exception(() => new Subject("actual").Should().Be(new Subject("expected")));

            Assert.NotNull(exception);
            Assert.Contains("formatted:global:actual", exception.Message);
            Assert.Contains("formatted:global:expected", exception.Message);
        }
        finally
        {
            Formatter.RemoveFormatter(formatter);
        }
    }

    [Fact]
    public void Failing_assertion_uses_ToString_for_an_unhandled_object()
    {
        var exception = Record.Exception(() =>
            new FallbackSubject("actual-value").Should().Be(new FallbackSubject("expected-value")));

        var assertionException = Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("actual-value", assertionException.Message);
        Assert.Contains("expected-value", assertionException.Message);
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

    [Fact]
    public void Explicit_test_framework_can_be_reset_and_registered_again()
    {
        var framework = new RecordingTestFramework();

        try
        {
            AssertionEngine.TestFramework = framework;
            var firstException = Record.Exception(() => 1.Should().Be(2));

            Assert.IsType<FrameworkFailureException>(firstException);
            Assert.Contains("to be 2", framework.Message);

            AssertionEngine.ResetToDefaults();
            var resetException = Record.Exception(() => 1.Should().Be(2));

            Assert.NotNull(resetException);
            Assert.NotEqual(typeof(FrameworkFailureException), resetException.GetType());

            AssertionEngine.TestFramework = framework;
            var registeredAgainException = Record.Exception(() => 1.Should().Be(2));

            Assert.IsType<FrameworkFailureException>(registeredAgainException);
            Assert.Contains("to be 2", framework.Message);
        }
        finally
        {
            AssertionEngine.ResetToDefaults();
        }
    }

    [Fact]
    public void Global_test_framework_setting_is_applied_and_reset()
    {
        try
        {
            var explicitlyRegisteredFramework = new RecordingTestFramework();
            AssertionEngine.TestFramework = explicitlyRegisteredFramework;
            AssertionEngine.Configuration.TestFramework = TestFramework.NUnit;

            var configuredException = Record.Exception(() => 1.Should().Be(2));
            Assert.IsType<InvalidOperationException>(configuredException);
            Assert.Contains("configured to use the test framework 'NUnit'", configuredException.Message);
            Assert.Null(explicitlyRegisteredFramework.Message);

            AssertionEngine.ResetToDefaults();

            var resetException = Record.Exception(() => 1.Should().Be(2));
            Assert.IsType<AssertionFailedException>(resetException);
        }
        finally
        {
            AssertionEngine.ResetToDefaults();
        }
    }

    [Fact]
    public void Unused_global_equivalency_configuration_does_not_affect_core_assertions()
    {
        try
        {
            AssertionEngine.Configuration.Equivalency.Modify(options => options.WithoutStrictOrdering());

            42.Should().Be(42);
            "value".Should().Be("value");
        }
        finally
        {
            AssertionEngine.ResetToDefaults();
        }
    }

    [Fact]
    public void Nested_scopes_inherit_formatters_without_leaking_inner_formatters()
    {
        string[] innerFailures = [];
        var outerException = Record.Exception(() =>
        {
            using var outerScope = new AssertionScope();
            outerScope.FormattingOptions.AddFormatter(new SubjectFormatter("outer"));

            using (var innerScope = new AssertionScope())
            {
                innerScope.FormattingOptions.AddFormatter(new SubjectFormatter("inner"));

                new Subject("actual").Should().Be(new Subject("expected"));
                innerFailures = innerScope.Discard();
            }

            new Subject("actual").Should().Be(new Subject("expected"));
        });

        Assert.Contains("formatted:inner:actual", innerFailures[0]);
        Assert.Contains("formatted:outer:actual", Assert.IsType<AssertionFailedException>(outerException).Message);

        var outsideScopeException = Record.Exception(() => new Subject("actual").Should().Be(new Subject("expected")));
        Assert.DoesNotContain("formatted:", outsideScopeException.Message);
    }

    [Fact]
    public async Task Missing_expected_async_exception_is_reported()
    {
        Func<Task> action = () => Task.CompletedTask;

        var exception = await Record.ExceptionAsync(() => action.Should().ThrowAsync<InvalidOperationException>());

        Assert.IsType<AssertionFailedException>(exception);
        Assert.Contains("no exception was thrown", exception.Message);
    }

    private sealed class Subject(string value)
    {
        public string Value { get; } = value;
    }

    private sealed class FallbackSubject(string value)
    {
        public override string ToString() => value;
    }

    private sealed class SubjectFormatter(string prefix) : IValueFormatter
    {
        public bool CanHandle(object value) => value is Subject;

        public void Format(
            object value,
            FormattedObjectGraph formattedGraph,
            FormattingContext context,
            FormatChild formatChild)
        {
            var subject = (Subject)value;
            formattedGraph.AddFragment($"formatted:{prefix}:{subject.Value}");
        }
    }

    private sealed class RecordingTestFramework : ITestFramework
    {
        public string Message { get; private set; }

        public bool IsAvailable => true;

        public void Throw(string message)
        {
            Message = message;
            throw new FrameworkFailureException(message);
        }
    }

    private sealed class FrameworkFailureException(string message) : Exception(message);
}
