namespace Nexid.Authz.Expressions;

internal abstract record Node(int Position);

internal sealed record LiteralNode(object? Value, int Position) : Node(Position);

/// <summary>A root variable: <c>subject</c>, <c>resource</c>, <c>action</c>, <c>context</c>, <c>env</c>.</summary>
internal sealed record VariableNode(string Name, int Position) : Node(Position);

internal sealed record MemberNode(Node Target, string Name, int Position) : Node(Position);

internal sealed record IndexNode(Node Target, Node Index, int Position) : Node(Position);

/// <summary>A function call; <see cref="Receiver"/> is set for method syntax (<c>s.startsWith('x')</c> = <c>startsWith(s, 'x')</c>).</summary>
internal sealed record CallNode(string Name, IReadOnlyList<Node> Arguments, int Position) : Node(Position);

internal sealed record UnaryNode(TokenKind Operator, Node Operand, int Position) : Node(Position);

internal sealed record BinaryNode(TokenKind Operator, Node Left, Node Right, int Position) : Node(Position);

internal sealed record ConditionalNode(Node Condition, Node Then, Node Else, int Position) : Node(Position);

internal sealed record ListNode(IReadOnlyList<Node> Items, int Position) : Node(Position);
