using System.Text.Json;
using Nexid.Authz.Expressions;

namespace Nexid.Authz.Tests.Expressions;

public sealed class ExpressionTestsExpressions
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private static EvaluationContext Context(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var variables = (IReadOnlyDictionary<string, object?>)Values.FromJson(doc.RootElement)!;
        return new EvaluationContext(variables, Now);
    }

    private static readonly EvaluationContext Sales = Context("""
        {"subject":{"department":"sales","level":3,"roles":["editor","viewer"],"ip":"10.1.2.3"},
         "resource":{"department":"sales","owner":"alice","tags":["q3","finance"]},
         "context":{}}
        """);

    [Theory]
    [InlineData("subject.department == resource.department", true)]
    [InlineData("subject.level >= 3 && 'editor' in subject.roles", true)]
    [InlineData("subject.level > 3 || resource.owner == 'alice'", true)]
    [InlineData("containsAny(resource.tags, ['hr', 'finance'])", true)]
    [InlineData("size(subject.roles) == 2", true)]
    [InlineData("startsWith(lower('Q3-Report'), 'q3')", true)]
    [InlineData("ipInRange(subject.ip, '10.0.0.0/8')", true)]
    [InlineData("ipInRange(subject.ip, '192.168.0.0/16')", false)]
    [InlineData("matches(resource.owner, '^a[a-z]+$')", true)]
    [InlineData("has(resource.classification)", false)]
    [InlineData("coalesce(resource.classification, 'public') == 'public'", true)]
    public void Evaluates(string source, bool expected) =>
        Assert.Equal(expected, ExpressionCompiler.Compile(source).IsTrue(Sales));

    [Fact]
    public void A_missing_attribute_is_an_error_not_false() =>
        Assert.Throws<EvaluationException>(() => ExpressionCompiler.Compile("resource.classification == 'secret'").IsTrue(Sales));

    [Theory]
    [InlineData("false && resource.classification == 'secret'", false)]
    [InlineData("true || resource.classification == 'secret'", true)]
    [InlineData("resource.classification == 'secret' && false", false)]
    public void Logical_operators_absorb_errors_when_the_other_side_decides(string source, bool expected) =>
        Assert.Equal(expected, ExpressionCompiler.Compile(source).IsTrue(Sales));

    [Fact]
    public void References_are_collected_for_lazy_fact_loading()
    {
        var e = ExpressionCompiler.Compile("'admins' in subject.groups && resource.owner == subject.id");
        Assert.True(e.ReadsAny("subject.groups"));
        Assert.False(e.ReadsAny("subject.roles"));
    }

    [Theory]
    [InlineData("subject.department ==")]
    [InlineData("unknownFunction(1)")]
    [InlineData("(1 + 2")]
    public void Rejects_invalid_expressions(string source) =>
        Assert.False(ExpressionCompiler.TryCompile(source, null, out _, out var error) || error is null);

    [Fact]
    public void Rejects_unknown_variables_when_restricted() =>
        Assert.False(ExpressionCompiler.TryCompile("secret.value == 1", ["subject", "resource"], out _, out _));
}
