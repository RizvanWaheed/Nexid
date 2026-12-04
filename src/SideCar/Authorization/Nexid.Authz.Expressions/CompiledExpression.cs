namespace Nexid.Authz.Expressions;

/// <summary>
/// A parsed, validated condition. Thread-safe and reusable: compile once (when a policy is saved or a snapshot is
/// built), evaluate many times.
/// </summary>
public sealed class CompiledExpression
{
    internal CompiledExpression(string source, Node root, IReadOnlySet<string> references)
    {
        Source = source;
        Root = root;
        References = references;
    }

    public string Source { get; }
    internal Node Root { get; }

    /// <summary>
    /// Attribute paths the expression reads, as far as they are static (<c>subject.department</c>, <c>resource.owner</c>,
    /// <c>subject.roles</c>); lets the caller fetch only the attributes it needs.
    /// </summary>
    public IReadOnlySet<string> References { get; }

    public bool ReadsAny(params string[] paths) => References.Any(r => paths.Any(p => r == p || r.StartsWith(p + ".", StringComparison.Ordinal)));

    public object? Evaluate(EvaluationContext context)
    {
        var value = new Evaluator(context).Evaluate(Root);
        return value is Missing ? throw new EvaluationException($"Attribute {Evaluator.Describe(Root)} is missing.") : value;
    }

    /// <summary>Evaluates a condition; anything but a bool is an <see cref="EvaluationException"/>.</summary>
    public bool IsTrue(EvaluationContext context) => Evaluator.Bool(Evaluate(context), "condition");

    public override string ToString() => Source;
}

public static class ExpressionCompiler
{
    public const int MaxLength = 8192;

    /// <summary>
    /// Parses and checks <paramref name="source"/>: syntax, known functions and arity, allowed root variables, and
    /// literal regular expressions. Throws <see cref="ExpressionException"/> with the position of the first problem.
    /// </summary>
    public static CompiledExpression Compile(string source, IReadOnlyCollection<string>? allowedVariables = null)
    {
        if (string.IsNullOrWhiteSpace(source)) throw new ExpressionException("The expression is empty.", 0);
        if (source.Length > MaxLength) throw new ExpressionException($"The expression is longer than {MaxLength} characters.", MaxLength);
        var root = Parser.Parse(source);
        var references = new HashSet<string>(StringComparer.Ordinal);
        Check(root, allowedVariables, references);
        return new CompiledExpression(source, root, references);
    }

    /// <summary>Compiles, returning the error message instead of throwing (for validation APIs).</summary>
    public static bool TryCompile(string source, IReadOnlyCollection<string>? allowedVariables, out CompiledExpression? expression, out string? error)
    {
        try
        {
            expression = Compile(source, allowedVariables);
            error = null;
            return true;
        }
        catch (ExpressionException ex)
        {
            expression = null;
            error = ex.Message;
            return false;
        }
    }

    private static void Check(Node node, IReadOnlyCollection<string>? allowed, HashSet<string> references)
    {
        switch (node)
        {
            case VariableNode v:
                if (allowed is not null && !allowed.Contains(v.Name))
                    throw new ExpressionException($"Unknown variable '{v.Name}'. Available: {string.Join(", ", allowed)}.", v.Position);
                references.Add(v.Name);
                break;
            case MemberNode m:
                Check(m.Target, allowed, references);
                if (Path(m) is { } path) references.Add(path);
                break;
            case IndexNode i:
                Check(i.Target, allowed, references);
                Check(i.Index, allowed, references);
                if (i.Index is LiteralNode { Value: string key } && Path(i.Target) is { } p) references.Add(p + "." + key);
                break;
            case CallNode c:
                if (!Functions.Arity.TryGetValue(c.Name, out var arity))
                    throw new ExpressionException($"Unknown function '{c.Name}'.", c.Position);
                if (c.Arguments.Count < arity.Min || c.Arguments.Count > arity.Max)
                    throw new ExpressionException($"{c.Name}() takes {(arity.Min == arity.Max ? arity.Min.ToString() : $"{arity.Min}–{arity.Max}")} arguments.", c.Position);
                if (c.Name == "matches" && c.Arguments[1] is LiteralNode { Value: string pattern })
                {
                    try { Evaluator.Regex(pattern); }
                    catch (EvaluationException ex) { throw new ExpressionException(ex.Message, c.Arguments[1].Position); }
                }
                if (c.Name == "duration" && c.Arguments[0] is LiteralNode { Value: string d })
                {
                    try { Functions.ParseDuration(d); }
                    catch (EvaluationException ex) { throw new ExpressionException(ex.Message, c.Arguments[0].Position); }
                }
                foreach (var a in c.Arguments) Check(a, allowed, references);
                break;
            case UnaryNode u:
                Check(u.Operand, allowed, references);
                break;
            case BinaryNode b:
                Check(b.Left, allowed, references);
                Check(b.Right, allowed, references);
                break;
            case ConditionalNode t:
                Check(t.Condition, allowed, references);
                Check(t.Then, allowed, references);
                Check(t.Else, allowed, references);
                break;
            case ListNode l:
                foreach (var item in l.Items) Check(item, allowed, references);
                break;
        }
    }

    private static string? Path(Node node) => node switch
    {
        VariableNode v => v.Name,
        MemberNode m when Path(m.Target) is { } p => p + "." + m.Name,
        _ => null,
    };
}
