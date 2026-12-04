using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Rebac.Domain;

/// <summary>
/// Parses the schema language:
/// <code>
/// definition user {}
///
/// definition group {
///     relation member: user | group#member
/// }
///
/// definition document {
///     relation parent: folder
///     relation owner: user
///     relation viewer: user | user:* | group#member
///     relation banned: user
///     permission edit = owner
///     permission view = (viewer + edit + parent->view) - banned
/// }
/// </code>
/// Operators, tightest first: <c>-&gt;</c> (arrow), <c>&amp;</c> (intersection), <c>+</c> (union), <c>-</c> (exclusion).
/// Use parentheses when in doubt. Comments: <c>// …</c> and <c>/* … */</c>.
/// </summary>
public static class SchemaParser
{
    public const int MaxSourceLength = 256 * 1024;
    public const int MaxTypes = 500;
    public const int MaxMembersPerType = 200;

    public static Schema Parse(string source)
    {
        if (source.Length > MaxSourceLength) throw new SchemaException($"The schema is longer than {MaxSourceLength / 1024} KB.", 1, 1);
        var p = new Cursor(Tokenize(source));
        var types = new Dictionary<string, TypeDefinition>(StringComparer.Ordinal);
        while (!p.AtEnd)
        {
            var def = Definition(p);
            if (!types.TryAdd(def.Name, def)) throw p.Error($"Type '{def.Name}' is defined twice.");
            if (types.Count > MaxTypes) throw p.Error($"More than {MaxTypes} types.");
        }
        var schema = new Schema(types, source);
        SchemaValidator.Validate(schema);
        return schema;
    }

    private static TypeDefinition Definition(Cursor p)
    {
        p.Keyword("definition");
        var name = p.Identifier("a type name");
        p.Expect("{");
        var relations = new Dictionary<string, RelationDefinition>(StringComparer.Ordinal);
        var permissions = new Dictionary<string, PermissionDefinition>(StringComparer.Ordinal);
        while (!p.Accept("}"))
        {
            if (p.AtEnd) throw p.Error($"Missing '}}' at the end of '{name}'.");
            var keyword = p.Identifier("relation or permission");
            var member = p.Identifier("a name");
            if (relations.ContainsKey(member) || permissions.ContainsKey(member)) throw p.Error($"'{name}#{member}' is defined twice.");
            if (keyword == "relation")
            {
                p.Expect(":");
                var allowed = new List<AllowedSubject> { AllowedSubjectRef(p) };
                while (p.Accept("|")) allowed.Add(AllowedSubjectRef(p));
                relations[member] = new RelationDefinition(member, allowed.Distinct().ToList());
            }
            else if (keyword == "permission")
            {
                p.Expect("=");
                permissions[member] = new PermissionDefinition(member, Exclusion(p));
            }
            else
            {
                throw p.Error($"Expected 'relation' or 'permission', found '{keyword}'.");
            }
            p.Accept(";");
            if (relations.Count + permissions.Count > MaxMembersPerType) throw p.Error($"'{name}' has more than {MaxMembersPerType} relations and permissions.");
        }
        return new TypeDefinition(name, relations, permissions);
    }

    private static AllowedSubject AllowedSubjectRef(Cursor p)
    {
        var type = p.Identifier("a subject type");
        if (p.Accept(":"))
        {
            p.Expect("*");
            return new AllowedSubject(type, Wildcard: true);
        }
        return p.Accept("#") ? new AllowedSubject(type, p.Identifier("a relation name")) : new AllowedSubject(type);
    }

    private static Rewrite Exclusion(Cursor p)
    {
        var left = Union(p);
        while (p.Accept("-")) left = new ExclusionRewrite(left, Union(p));
        return left;
    }

    private static Rewrite Union(Cursor p)
    {
        var items = new List<Rewrite> { Intersection(p) };
        while (p.Accept("+")) items.Add(Intersection(p));
        return items.Count == 1 ? items[0] : new UnionRewrite(items);
    }

    private static Rewrite Intersection(Cursor p)
    {
        var items = new List<Rewrite> { Primary(p) };
        while (p.Accept("&")) items.Add(Primary(p));
        return items.Count == 1 ? items[0] : new IntersectionRewrite(items);
    }

    private static Rewrite Primary(Cursor p)
    {
        if (p.Accept("("))
        {
            var inner = Exclusion(p);
            p.Expect(")");
            return inner;
        }
        var name = p.Identifier("a relation, permission, arrow or nil");
        if (name == "nil") return new NilRewrite();
        return p.Accept("->") ? new ArrowRewrite(name, p.Identifier("a permission after '->'")) : new ComputedRewrite(name);
    }

    private readonly record struct Token(string Text, int Line, int Column, bool IsIdentifier);

    private static List<Token> Tokenize(string s)
    {
        var tokens = new List<Token>();
        int i = 0, line = 1, col = 1;
        void Advance(int n)
        {
            for (var k = 0; k < n; k++)
            {
                if (s[i] == '\n') { line++; col = 1; } else col++;
                i++;
            }
        }
        while (i < s.Length)
        {
            var c = s[i];
            if (char.IsWhiteSpace(c)) { Advance(1); continue; }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/')
            {
                while (i < s.Length && s[i] != '\n') Advance(1);
                continue;
            }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '*')
            {
                var (l0, c0) = (line, col);
                Advance(2);
                while (i + 1 < s.Length && !(s[i] == '*' && s[i + 1] == '/')) Advance(1);
                if (i + 1 >= s.Length) throw new SchemaException("Unterminated comment.", l0, c0);
                Advance(2);
                continue;
            }
            if (c is >= 'a' and <= 'z' or '_' or >= 'A' and <= 'Z')
            {
                var (l0, c0, start) = (line, col, i);
                while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) Advance(1);
                var word = s[start..i];
                if (!Identifiers.IsType(word)) throw new SchemaException($"'{word}': names are lower-case letters, digits and '_', starting with a letter.", l0, c0);
                tokens.Add(new Token(word, l0, c0, true));
                continue;
            }
            if (c == '-' && i + 1 < s.Length && s[i + 1] == '>')
            {
                tokens.Add(new Token("->", line, col, false));
                Advance(2);
                continue;
            }
            if ("{}:|#*=+-&();".Contains(c))
            {
                tokens.Add(new Token(c.ToString(), line, col, false));
                Advance(1);
                continue;
            }
            throw new SchemaException($"Unexpected character '{c}'.", line, col);
        }
        tokens.Add(new Token("", line, col, false));
        return tokens;
    }

    private sealed class Cursor(List<Token> tokens)
    {
        private int _i;
        private Token Current => tokens[_i];
        public bool AtEnd => _i >= tokens.Count - 1;

        public bool Accept(string text)
        {
            if (Current.IsIdentifier || Current.Text != text) return false;
            _i++;
            return true;
        }

        public void Expect(string text)
        {
            if (!Accept(text)) throw Error($"Expected '{text}' but found '{(AtEnd ? "end of schema" : Current.Text)}'.");
        }

        public void Keyword(string keyword)
        {
            if (!Current.IsIdentifier || Current.Text != keyword) throw Error($"Expected '{keyword}' but found '{(AtEnd ? "end of schema" : Current.Text)}'.");
            _i++;
        }

        public string Identifier(string what)
        {
            if (!Current.IsIdentifier) throw Error($"Expected {what} but found '{(AtEnd ? "end of schema" : Current.Text)}'.");
            return tokens[_i++].Text;
        }

        public SchemaException Error(string message) => new(message, Current.Line, Current.Column);
    }
}

/// <summary>A schema error with its line and column (1-based).</summary>
public sealed class SchemaException(string message, int line, int column)
    : Exception(line > 0 ? $"{message} (line {line}, column {column})" : message)
{
    public int Line { get; } = line;
    public int Column { get; } = column;
}
