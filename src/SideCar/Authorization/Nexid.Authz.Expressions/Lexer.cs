using System.Globalization;
using System.Text;

namespace Nexid.Authz.Expressions;

internal enum TokenKind
{
    End, Identifier, Number, String, True, False, Null,
    LParen, RParen, LBracket, RBracket, Comma, Dot, Question, Colon,
    Or, And, Not, Eq, Ne, Lt, Le, Gt, Ge, In, Plus, Minus, Star, Slash, Percent,
}

internal readonly record struct Token(TokenKind Kind, string Text, int Position, object? Value = null);

internal static class Lexer
{
    public static List<Token> Tokenize(string source)
    {
        var tokens = new List<Token>();
        var i = 0;
        while (true)
        {
            while (i < source.Length && char.IsWhiteSpace(source[i])) i++;
            if (i >= source.Length) { tokens.Add(new Token(TokenKind.End, "", i)); return tokens; }
            var c = source[i];
            var start = i;

            if (char.IsLetter(c) || c == '_')
            {
                while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                var word = source[start..i];
                tokens.Add(word switch
                {
                    "true" => new Token(TokenKind.True, word, start, true),
                    "false" => new Token(TokenKind.False, word, start, false),
                    "null" => new Token(TokenKind.Null, word, start),
                    "in" => new Token(TokenKind.In, word, start),
                    "and" => new Token(TokenKind.And, word, start),
                    "or" => new Token(TokenKind.Or, word, start),
                    "not" => new Token(TokenKind.Not, word, start),
                    _ => new Token(TokenKind.Identifier, word, start),
                });
                continue;
            }

            if (char.IsDigit(c))
            {
                while (i < source.Length && (char.IsDigit(source[i]) || source[i] == '.' || source[i] == '_')) i++;
                var text = source[start..i].Replace("_", "", StringComparison.Ordinal);
                if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
                    throw new ExpressionException($"Invalid number '{source[start..i]}'.", start);
                tokens.Add(new Token(TokenKind.Number, source[start..i], start, number));
                continue;
            }

            if (c is '\'' or '"')
            {
                var sb = new StringBuilder();
                i++;
                while (true)
                {
                    if (i >= source.Length) throw new ExpressionException("Unterminated string.", start);
                    var ch = source[i++];
                    if (ch == c) break;
                    if (ch == '\\')
                    {
                        if (i >= source.Length) throw new ExpressionException("Unterminated escape.", i);
                        var e = source[i++];
                        sb.Append(e switch
                        {
                            'n' => '\n', 't' => '\t', 'r' => '\r', '\\' => '\\', '\'' => '\'', '"' => '"',
                            _ => throw new ExpressionException($"Unknown escape '\\{e}'.", i - 2),
                        });
                        continue;
                    }
                    sb.Append(ch);
                }
                tokens.Add(new Token(TokenKind.String, source[start..i], start, sb.ToString()));
                continue;
            }

            string two = i + 1 < source.Length ? source.Substring(i, 2) : "";
            (TokenKind kind, int length) op = two switch
            {
                "||" => (TokenKind.Or, 2),
                "&&" => (TokenKind.And, 2),
                "==" => (TokenKind.Eq, 2),
                "!=" => (TokenKind.Ne, 2),
                "<=" => (TokenKind.Le, 2),
                ">=" => (TokenKind.Ge, 2),
                _ => c switch
                {
                    '(' => (TokenKind.LParen, 1), ')' => (TokenKind.RParen, 1),
                    '[' => (TokenKind.LBracket, 1), ']' => (TokenKind.RBracket, 1),
                    ',' => (TokenKind.Comma, 1), '.' => (TokenKind.Dot, 1),
                    '?' => (TokenKind.Question, 1), ':' => (TokenKind.Colon, 1),
                    '!' => (TokenKind.Not, 1), '<' => (TokenKind.Lt, 1), '>' => (TokenKind.Gt, 1),
                    '+' => (TokenKind.Plus, 1), '-' => (TokenKind.Minus, 1), '*' => (TokenKind.Star, 1),
                    '/' => (TokenKind.Slash, 1), '%' => (TokenKind.Percent, 1),
                    _ => throw new ExpressionException($"Unexpected character '{c}'.", i),
                },
            };
            tokens.Add(new Token(op.kind, source.Substring(i, op.length), i));
            i += op.length;
        }
    }
}
