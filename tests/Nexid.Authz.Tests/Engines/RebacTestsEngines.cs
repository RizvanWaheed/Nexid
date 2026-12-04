using Nexid.Authz.Rebac.Domain;

namespace Nexid.Authz.Tests.Engines;

public sealed class RebacTestsEngines
{
    private const string SchemaText = """
        definition user {}

        definition group {
            relation member: user | group#member
        }

        definition folder {
            relation parent: folder
            relation viewer: user | group#member | user:*
            permission view = viewer + parent->view
        }

        definition document {
            relation parent: folder
            relation owner: user
            relation editor: user | group#member
            relation viewer: user | group#member
            relation banned: user
            permission edit = owner + editor
            permission view = (viewer + edit + parent->view) - banned
            permission audit = edit & viewer
        }
        """;

    private sealed class MemoryReader(params string[] tuples) : ITupleReader
    {
        private readonly List<TupleKey> _tuples = tuples.Select(TupleKey.Parse).ToList();

        public Task<IReadOnlyList<TupleKey>> ReadAsync(string objectType, string objectId, string relation, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<TupleKey>>(_tuples.Where(t => t.ObjectType == objectType && t.ObjectId == objectId && t.Relation == relation).ToList());
    }

    private static readonly Schema Schema = SchemaParser.Parse(SchemaText);

    private static async Task<bool> Allowed(ITupleReader reader, string obj, string permission, string subject)
    {
        var (type, id) = (obj.Split(':')[0], obj.Split(':')[1]);
        var hash = subject.IndexOf('#');
        var s = hash < 0 ? subject : subject[..hash];
        var subjectRef = new SubjectRef(s.Split(':')[0], s.Split(':')[1], hash < 0 ? null : subject[(hash + 1)..]);
        return (await new Checker(Schema, reader).CheckAsync(type, id, permission, subjectRef, explain: true, TestContext.Current.CancellationToken)).Allowed;
    }

    [Fact]
    public void Parses_types_relations_and_permissions()
    {
        Assert.Equal(new[] { "document", "folder", "group", "user" }, Schema.Types.Keys.Order());
        Assert.True(Schema.Find("document")!.Has("view"));
        Assert.False(Schema.Find("document")!.Has("delete"));
    }

    [Theory]
    [InlineData("definition doc { relation owner: nobody }")]
    [InlineData("definition doc { permission view = missing }")]
    [InlineData("definition doc { relation owner: user ")]
    public void Rejects_invalid_schemas(string text) => Assert.ThrowsAny<Exception>(() => SchemaParser.Parse(text));

    [Fact]
    public async Task Union_arrow_and_nested_groups()
    {
        var reader = new MemoryReader(
            "document:q3#parent@folder:finance",
            "folder:finance#parent@folder:root",
            "folder:root#viewer@group:staff#member",
            "group:staff#member@group:finance_team#member",
            "group:finance_team#member@user:bob",
            "document:q3#owner@user:alice");
        Assert.True(await Allowed(reader, "document:q3", "edit", "user:alice"));
        Assert.True(await Allowed(reader, "document:q3", "view", "user:alice"));
        Assert.True(await Allowed(reader, "document:q3", "view", "user:bob"));   // q3 → finance → root → staff → finance_team
        Assert.False(await Allowed(reader, "document:q3", "edit", "user:bob"));
        Assert.True(await Allowed(reader, "document:q3", "view", "group:staff#member"));
    }

    [Fact]
    public async Task Exclusion_and_intersection()
    {
        var reader = new MemoryReader(
            "document:d#viewer@user:carol",
            "document:d#banned@user:carol",
            "document:d#editor@user:dan",
            "document:d#viewer@user:dan");
        Assert.False(await Allowed(reader, "document:d", "view", "user:carol"));
        Assert.True(await Allowed(reader, "document:d", "audit", "user:dan"));
        Assert.False(await Allowed(new MemoryReader("document:d#editor@user:dan"), "document:d", "audit", "user:dan"));
    }

    [Fact]
    public async Task Public_wildcard()
    {
        var reader = new MemoryReader("folder:pub#viewer@user:*");
        Assert.True(await Allowed(reader, "folder:pub", "view", "user:anyone"));
    }

    [Fact]
    public async Task Cycles_terminate()
    {
        var reader = new MemoryReader(
            "group:a#member@group:b#member",
            "group:b#member@group:a#member",
            "folder:x#viewer@group:a#member");
        Assert.False(await Allowed(reader, "folder:x", "view", "user:zed"));
    }

    [Fact]
    public void Tuples_must_fit_the_schema()
    {
        TupleRules.Ensure(Schema, TupleKey.Parse("document:d#owner@user:alice"));
        Assert.ThrowsAny<Exception>(() => TupleRules.Ensure(Schema, TupleKey.Parse("document:d#owner@group:x#member")));
        Assert.ThrowsAny<Exception>(() => TupleRules.Ensure(Schema, TupleKey.Parse("document:d#view@user:alice"))); // permissions are computed
    }

    [Theory]
    [InlineData("document:q3#viewer@user:alice")]
    [InlineData("document:q3#viewer@group:finance#member")]
    [InlineData("folder:pub#viewer@user:*")]
    public void Tuple_text_round_trips(string text) => Assert.Equal(text, TupleKey.Parse(text).ToString());
}
