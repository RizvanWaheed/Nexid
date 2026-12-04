namespace Nexid.Authz.Expressions;

/// <summary>
/// Recursive-descent parser. Precedence, lowest first: <c>?:</c> · <c>||</c> · <c>&amp;&amp;</c> · <c>== !=</c> ·
/// <c>&lt; &lt;= &gt; &gt;= in</c> · <c>+ -</c> · <c>* / %</c> · unary <c>! -</c> · member, index and call.
/// </summary>
internal sealed class Parser
{
    public const int MaxDepth = 64;
    public const int MaxNodes = 1000;

    private readonly List<Token> _tokens;
    private int _pos;
    private int _depth;
    private int _nodes;

    private Parser(List<Token> tokens) => _tokens = tokens;

    public static Node Parse(string source)
    {
        var parser = new Parser(Lexer.Tokenize(source));
        var node = parser.Conditional();
        if (parser.Peek.Kind != TokenKind.End) throw new ExpressionException($"Unexpected '{parser.Peek.Text}'.", parser.Peek.Position);
        return node;
    }

    private Token Peek => _tokens[_pos];

    private Token Next() => _tokens[_pos++];

    private bool Accept(TokenKind kind)
    {
        if (Peek.Kind != kind) return false;
        _pos++;
        return true;
    }

    private Token Expect(TokenKind kind, string what)
    {
        if (Peek.Kind != kind) throw new ExpressionException($"Expected {what} but found '{(Peek.Kind == TokenKind.End ? "end" : Peek.Text)}'.", Peek.Position);
        return Next();
    }

    private T Count<T>(T node) where T : Node
    {
        if (++_nodes > MaxNodes) throw new ExpressionException($"Expression is too large (more than {MaxNodes} nodes).", node.Position);
        return node;
    }

    private Node Conditional()
    {
        if (++_depth > MaxDepth) throw new ExpressionException($"Expression is nested too deeply (more than {MaxDepth} levels).", Peek.Position);
        try
        {
            var condition = Or();
            if (!Accept(TokenKind.Question)) return condition;
            var then = Conditional();
            Expect(TokenKind.Colon, "':'");
            var otherwise = Conditional();
            return Count(new ConditionalNode(condition, then, otherwise, condition.Position));
        }
        finally
        {
            _depth--;
        }
    }

    private Node Or() => LeftAssociative(And, TokenKind.Or);

    private Node And() => LeftAssociative(Equality, TokenKind.And);

    private Node Equality() => LeftAssociative(Relational, TokenKind.Eq, TokenKind.Ne);

    private Node Relational() => LeftAssociative(Additive, TokenKind.Lt, TokenKind.Le, TokenKind.Gt, TokenKind.Ge, TokenKind.In);

    private Node Additive() => LeftAssociative(Multiplicative, TokenKind.Plus, TokenKind.Minus);

    private Node Multiplicative() => LeftAssociative(Unary, TokenKind.Star, TokenKind.Slash, TokenKind.Percent);

    private Node LeftAssociative(Func<Node> operand, params TokenKind[] operators)
    {
        var left = operand();
        while (operators.Contains(Peek.Kind))
        {
            var op = Next();
            left = Count(new BinaryNode(op.Kind, left, operand(), op.Position));
        }
        return left;
    }

    private Node Unary()
    {
        if (Peek.Kind is TokenKind.Not or TokenKind.Minus)
        {
            var op = Next();
            if (op.Kind == TokenKind.Not && Peek.Kind == TokenKind.In) throw new ExpressionException("Use !(x in list) for 'not in'.", op.Position);
            if (++_depth > MaxDepth) throw new ExpressionException("Expression is nested too deeply.", op.Position);
            try { return Count(new UnaryNode(op.Kind, Unary(), op.Position)); }
            finally { _depth--; }
        }
        return Postfix();
    }

    private Node Postfix()
    {
        var node = Primary();
        while (true)
        {
            if (Accept(TokenKind.Dot))
            {
                var name = Expect(TokenKind.Identifier, "a member name");
                if (Peek.Kind == TokenKind.LParen)
                {
                    Next();
                    var args = new List<Node> { node };
                    args.AddRange(Arguments());
                    node = Count(new CallNode(name.Text, args, name.Position));
                }
                else
                {
                    node = Count(new MemberNode(node, name.Text, name.Position));
                }
            }
            else if (Peek.Kind == TokenKind.LBracket)
            {
                var open = Next();
                var index = Conditional();
                Expect(TokenKind.RBracket, "']'");
                node = Count(new IndexNode(node, index, open.Position));
            }
            else
            {
                return node;
            }
        }
    }

    private List<Node> Arguments()
    {
        var args = new List<Node>();
        if (Accept(TokenKind.RParen)) return args;
        do args.Add(Conditional());
        while (Accept(TokenKind.Comma));
        Expect(TokenKind.RParen, "')'");
        return args;
    }

    private Node Primary()
    {
        var t = Next();
        switch (t.Kind)
        {
            case TokenKind.Number:
            case TokenKind.String:
            case TokenKind.True:
            case TokenKind.False:
                return Count(new LiteralNode(t.Value, t.Position));
            case TokenKind.Null:
                return Count(new LiteralNode(null, t.Position));
            case TokenKind.LParen:
                var inner = Conditional();
                Expect(TokenKind.RParen, "')'");
                return inner;
            case TokenKind.LBracket:
                var items = new List<Node>();
                if (!Accept(TokenKind.RBracket))
                {
                    do items.Add(Conditional());
                    while (Accept(TokenKind.Comma));
                    Expect(TokenKind.RBracket, "']'");
                }
                return Count(new ListNode(items, t.Position));
            case TokenKind.Identifier:
                if (Accept(TokenKind.LParen)) return Count(new CallNode(t.Text, Arguments(), t.Position));
                return Count(new VariableNode(t.Text, t.Position));
            default:
                throw new ExpressionException($"Unexpected '{(t.Kind == TokenKind.End ? "end of expression" : t.Text)}'.", t.Position);
        }
    }
}
