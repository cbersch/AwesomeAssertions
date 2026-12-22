using AwesomeAssertions.Execution;
using AwesomeAssertions.Formatting;
using Xunit;
#if NET
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
#endif

namespace AwesomeAssertions.Specs.Formatting;

public class FormatterCycleSpecs
{
    [Fact]
#if NET
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicMethods, typeof(EquatableNode))]
#endif
    public void When_a_custom_formatter_follows_a_cycle_on_an_equatable_object()
    {
        using var scope = new AssertionScope();
        scope.FormattingOptions.AddFormatter(new NodeFormatter());

        var node = new EquatableNode("node");
        node.Next = node;

        string result = Formatter.ToString(node, new FormattingOptions { MaxDepth = 2 });

#if NET
        string expected = RuntimeFeature.IsDynamicCodeSupported ? "Maximum recursion depth" : "Cyclic reference";
#else
        const string expected = "Maximum recursion depth";
#endif
        result.Should().Contain(expected);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void When_equal_objects_are_siblings_they_should_not_be_reported_as_a_cycle(bool sameInstance)
    {
        using var scope = new AssertionScope();
        scope.FormattingOptions.AddFormatter(new NodeFormatter());

        var first = new EquatableNode("first");
        var second = sameInstance ? first : new EquatableNode("second");

        string result = Formatter.ToString(new[] { first, second });

        result.Should().NotContain("Cyclic reference");
    }

    private sealed class EquatableNode(string name)
    {
        public string Name { get; } = name;

        public EquatableNode Next { get; set; }

        public override bool Equals(object obj) => obj is EquatableNode;

        public override int GetHashCode() => 0;
    }

    private sealed class NodeFormatter : IValueFormatter
    {
        public bool CanHandle(object value) => value is EquatableNode;

        public void Format(object value, FormattedObjectGraph formattedGraph, FormattingContext context, FormatChild formatChild)
        {
            var node = (EquatableNode)value;
            formattedGraph.AddFragment(node.Name);
            if (node.Next is not null)
            {
                formatChild("Next", node.Next, formattedGraph);
            }
        }
    }
}
