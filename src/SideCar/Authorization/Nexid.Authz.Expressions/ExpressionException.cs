namespace Nexid.Authz.Expressions;

/// <summary>A syntax or compile error, with the character position in the source.</summary>
public sealed class ExpressionException(string message, int position) : Exception($"{message} (at {position})")
{
    public int Position { get; } = position;
    public string Detail { get; } = message;
}

/// <summary>
/// Evaluation could not produce a value: a referenced attribute is missing, a type does not fit an operator, or a
/// limit was hit. Policies treat this as Indeterminate (fail closed), never as false.
/// </summary>
public sealed class EvaluationException(string message) : Exception(message);
