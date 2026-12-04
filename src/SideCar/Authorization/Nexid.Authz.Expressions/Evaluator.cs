using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Nexid.Authz.Expressions;

/// <summary>Variables and clock of one evaluation.</summary>
public sealed class EvaluationContext(IReadOnlyDictionary<string, object?> variables, DateTimeOffset now)
{
    public IReadOnlyDictionary<string, object?> Variables { get; } = variables;
    public DateTimeOffset Now { get; } = now;

    /// <summary>Upper bound of evaluation steps (guards against pathological expressions over large lists).</summary>
    public int MaxSteps { get; init; } = 100_000;
}

internal sealed class Evaluator(EvaluationContext context)
{
    private static readonly ConcurrentDictionary<string, Regex> Regexes = new(StringComparer.Ordinal);
    internal static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(50);
    private int _steps;

    public object? Evaluate(Node node)
    {
        if (++_steps > context.MaxSteps) throw new EvaluationException("Evaluation step limit exceeded.");
        switch (node)
        {
            case LiteralNode l:
                return l.Value;
            case VariableNode v:
                return context.Variables.TryGetValue(v.Name, out var root) ? root : Missing.Instance;
            case MemberNode m:
                return Member(Evaluate(m.Target), m.Name);
            case IndexNode ix:
                return Index(Evaluate(ix.Target), Evaluate(ix.Index));
            case ListNode list:
                return list.Items.Select(i => Present(Evaluate(i), i)).ToList();
            case UnaryNode u:
                var operand = Present(Evaluate(u.Operand), u.Operand);
                return u.Operator switch
                {
                    TokenKind.Not => !Bool(operand, "!"),
                    TokenKind.Minus => operand switch
                    {
                        decimal d => -d,
                        TimeSpan t => -t,
                        _ => throw Type("-", operand),
                    },
                    _ => throw new EvaluationException($"Unknown unary operator {u.Operator}."),
                };
            case ConditionalNode c:
                return Bool(Present(Evaluate(c.Condition), c.Condition), "?:") ? Evaluate(c.Then) : Evaluate(c.Else);
            case BinaryNode b when b.Operator is TokenKind.And or TokenKind.Or:
                return Logical(b);
            case BinaryNode b:
                return Binary(b.Operator, Present(Evaluate(b.Left), b.Left), Present(Evaluate(b.Right), b.Right));
            case CallNode call:
                return Functions.Invoke(this, call);
            default:
                throw new EvaluationException($"Unknown node {node.GetType().Name}.");
        }
    }

    /// <summary>
    /// <c>&amp;&amp;</c> and <c>||</c> absorb errors when the other side decides (CEL semantics): <c>false &amp;&amp; error</c> is false,
    /// <c>true || error</c> is true, in either order. Otherwise the error propagates.
    /// </summary>
    private bool Logical(BinaryNode b)
    {
        var decisive = b.Operator == TokenKind.Or;
        Exception? leftError = null;
        try
        {
            if (Bool(Present(Evaluate(b.Left), b.Left), b.Operator == TokenKind.And ? "&&" : "||") == decisive) return decisive;
        }
        catch (EvaluationException ex)
        {
            leftError = ex;
        }
        var right = Bool(Present(Evaluate(b.Right), b.Right), b.Operator == TokenKind.And ? "&&" : "||");
        if (right == decisive) return decisive;
        if (leftError is not null) throw leftError;
        return !decisive;
    }

    private static object? Binary(TokenKind op, object? left, object? right)
    {
        switch (op)
        {
            case TokenKind.Eq: return Values.AreEqual(left, right);
            case TokenKind.Ne: return !Values.AreEqual(left, right);
            case TokenKind.In:
                return right switch
                {
                    IReadOnlyList<object?> list => list.Any(x => Values.AreEqual(x, left)),
                    IReadOnlyDictionary<string, object?> map when left is string key => map.ContainsKey(key),
                    string s when left is string part => s.Contains(part, StringComparison.Ordinal),
                    _ => throw new EvaluationException($"'in' needs a list, map or string on the right, not {Values.TypeName(right)}."),
                };
            case TokenKind.Lt or TokenKind.Le or TokenKind.Gt or TokenKind.Ge:
                var c = Compare(left, right, op);
                return op switch { TokenKind.Lt => c < 0, TokenKind.Le => c <= 0, TokenKind.Gt => c > 0, _ => c >= 0 };
            case TokenKind.Plus:
                return (left, right) switch
                {
                    (decimal a, decimal b) => Checked(() => a + b),
                    (string a, string b) => a.Length + b.Length > 1_000_000 ? throw new EvaluationException("String too long.") : a + b,
                    (IReadOnlyList<object?> a, IReadOnlyList<object?> b) => a.Concat(b).ToList(),
                    (DateTimeOffset a, TimeSpan b) => a + b,
                    (TimeSpan a, DateTimeOffset b) => b + a,
                    (TimeSpan a, TimeSpan b) => a + b,
                    _ => throw Type("+", left, right),
                };
            case TokenKind.Minus:
                return (left, right) switch
                {
                    (decimal a, decimal b) => Checked(() => a - b),
                    (DateTimeOffset a, DateTimeOffset b) => a - b,
                    (DateTimeOffset a, TimeSpan b) => a - b,
                    (TimeSpan a, TimeSpan b) => a - b,
                    _ => throw Type("-", left, right),
                };
            case TokenKind.Star:
                return (left, right) is (decimal a1, decimal b1) ? Checked(() => a1 * b1) : throw Type("*", left, right);
            case TokenKind.Slash:
                return (left, right) is (decimal a2, decimal b2)
                    ? b2 == 0 ? throw new EvaluationException("Division by zero.") : a2 / b2
                    : throw Type("/", left, right);
            case TokenKind.Percent:
                return (left, right) is (decimal a3, decimal b3)
                    ? b3 == 0 ? throw new EvaluationException("Division by zero.") : a3 % b3
                    : throw Type("%", left, right);
            default:
                throw new EvaluationException($"Unknown operator {op}.");
        }
    }

    private static int Compare(object? left, object? right, TokenKind op) => (left, right) switch
    {
        (decimal a, decimal b) => a.CompareTo(b),
        (string a, string b) => string.CompareOrdinal(a, b),
        (DateTimeOffset a, DateTimeOffset b) => a.CompareTo(b),
        (TimeSpan a, TimeSpan b) => a.CompareTo(b),
        _ => throw Type(op switch { TokenKind.Lt => "<", TokenKind.Le => "<=", TokenKind.Gt => ">", _ => ">=" }, left, right),
    };

    private static decimal Checked(Func<decimal> f)
    {
        try { return f(); }
        catch (OverflowException) { throw new EvaluationException("Numeric overflow."); }
    }

    private static object? Member(object? target, string name) => target switch
    {
        Missing => Missing.Instance,
        IReadOnlyDictionary<string, object?> map => map.TryGetValue(name, out var v) ? v : Missing.Instance,
        null => Missing.Instance,
        _ => throw new EvaluationException($"Cannot read '{name}' of a {Values.TypeName(target)}."),
    };

    private static object? Index(object? target, object? index) => (target, index) switch
    {
        (Missing, _) => Missing.Instance,
        (_, Missing) => Missing.Instance,
        (IReadOnlyDictionary<string, object?> map, string key) => map.TryGetValue(key, out var v) ? v : Missing.Instance,
        (IReadOnlyList<object?> list, decimal i) when i == decimal.Truncate(i) => i >= 0 && i < list.Count ? list[(int)i] : Missing.Instance,
        (string s, decimal i) when i == decimal.Truncate(i) => i >= 0 && i < s.Length ? s[(int)i].ToString() : Missing.Instance,
        _ => throw new EvaluationException($"Cannot index a {Values.TypeName(target)} with a {Values.TypeName(index)}."),
    };

    /// <summary>Turns "attribute missing" into an error naming the attribute.</summary>
    internal static object? Present(object? value, Node node) =>
        value is Missing ? throw new EvaluationException($"Attribute {Describe(node)} is missing.") : value;

    internal static string Describe(Node node) => node switch
    {
        VariableNode v => v.Name,
        MemberNode m => Describe(m.Target) + "." + m.Name,
        IndexNode i => Describe(i.Target) + "[…]",
        CallNode c => c.Name + "(…)",
        _ => "value",
    };

    internal static bool Bool(object? value, string op) =>
        value is bool b ? b : throw new EvaluationException($"'{op}' needs a bool, not {Values.TypeName(value)}.");

    internal static EvaluationException Type(string op, object? left, object? right = null) =>
        new(right is null && op is "-" or "!"
            ? $"'{op}' cannot be applied to {Values.TypeName(left)}."
            : $"'{op}' cannot be applied to {Values.TypeName(left)} and {Values.TypeName(right)}.");

    internal EvaluationContext Context => context;

    internal static Regex Regex(string pattern)
    {
        if (pattern.Length > 512) throw new EvaluationException("Regular expression is too long.");
        try
        {
            return Regexes.GetOrAdd(pattern, p => new Regex(p, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, RegexTimeout));
        }
        catch (ArgumentException ex)
        {
            throw new EvaluationException($"Invalid regular expression: {ex.Message}");
        }
    }

    internal static decimal Number(object? value, string function) =>
        value is decimal d ? d : throw new EvaluationException($"{function}() needs a number, not {Values.TypeName(value)}.");

    internal static string Text(object? value, string function) =>
        value is string s ? s : throw new EvaluationException($"{function}() needs a string, not {Values.TypeName(value)}.");

    internal static IReadOnlyList<object?> List(object? value, string function) =>
        value is IReadOnlyList<object?> l ? l : throw new EvaluationException($"{function}() needs a list, not {Values.TypeName(value)}.");

    internal static DateTimeOffset Time(object? value, string function) => value switch
    {
        DateTimeOffset t => t,
        string s when DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed) => parsed,
        _ => throw new EvaluationException($"{function}() needs a timestamp, not {Values.TypeName(value)}."),
    };

    internal static IPAddress Ip(object? value, string function) =>
        value is string s && IPAddress.TryParse(s, out var ip) ? ip : throw new EvaluationException($"{function}() needs an IP address string.");
}
