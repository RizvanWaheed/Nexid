using System.Formats.Asn1;
using System.Text;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;
using Nexid.Protocol.LdapServer.Domain.Filters;
using Nexid.Protocol.LdapServer.Infrastructure.Protocol;

namespace Nexid.Tests.LdapServer;

public sealed class LdapCodecTestsLdapServer
{
    private static Asn1Tag App(int n, bool c) => new(TagClass.Application, n, c);
    private static Asn1Tag Ctx(int n, bool c = false) => new(TagClass.ContextSpecific, n, c);
    private static byte[] U(string s) => Encoding.UTF8.GetBytes(s);

    [Fact]
    public void Decodes_simple_bind()
    {
        var w = new AsnWriter(AsnEncodingRules.BER);
        using (w.PushSequence())
        {
            w.WriteInteger(1);
            using (w.PushSequence(App(0, true)))
            {
                w.WriteInteger(3);
                w.WriteOctetString(U("cn=svc,o=vpn,dc=acme,dc=nexid"));
                w.WriteOctetString(U("s3cret"), Ctx(0));
            }
        }
        var message = LdapCodecProtocol.Decode(w.Encode());
        var bind = Assert.IsType<LdapBindRequestContracts>(message.Operation);
        Assert.Equal((1, 3, "cn=svc,o=vpn,dc=acme,dc=nexid", "s3cret"), (message.MessageId, bind.Version, bind.Name, bind.Password));
    }

    [Fact]
    public void Decodes_search_with_nested_filter_and_paging_control()
    {
        var w = new AsnWriter(AsnEncodingRules.BER);
        using (w.PushSequence())
        {
            w.WriteInteger(7);
            using (w.PushSequence(App(3, true)))
            {
                w.WriteOctetString(U("ou=users,o=vpn,dc=acme,dc=nexid"));
                w.WriteEnumeratedValue(SearchScope.WholeSubtree);
                w.WriteEnumeratedValue(SearchScope.BaseObject); // derefAliases: never
                w.WriteInteger(0);
                w.WriteInteger(0);
                w.WriteBoolean(false);
                using (w.PushSetOf(Ctx(0, true)))                       // (&
                {
                    using (w.PushSequence(Ctx(3, true)))                // (objectClass=inetOrgPerson)
                    {
                        w.WriteOctetString(U("objectClass"));
                        w.WriteOctetString(U("inetOrgPerson"));
                    }
                    using (w.PushSequence(Ctx(4, true)))                // (mail=*@example.com)
                    {
                        w.WriteOctetString(U("mail"));
                        using (w.PushSequence()) w.WriteOctetString(U("@example.com"), Ctx(2));
                    }
                    using (w.PushSequence(Ctx(2, true)))                // (!(uid=bob))
                    using (w.PushSequence(Ctx(3, true)))
                    {
                        w.WriteOctetString(U("uid"));
                        w.WriteOctetString(U("bob"));
                    }
                }
                using (w.PushSequence())
                {
                    w.WriteOctetString(U("uid"));
                    w.WriteOctetString(U("mail"));
                }
            }
            using (w.PushSequence(Ctx(0, true)))
            using (w.PushSequence())
            {
                w.WriteOctetString(U(LdapControlContracts.PagedResults));
                var v = new AsnWriter(AsnEncodingRules.BER);
                using (v.PushSequence())
                {
                    v.WriteInteger(50);
                    v.WriteOctetString([]);
                }
                w.WriteOctetString(v.Encode());
            }
        }

        var message = LdapCodecProtocol.Decode(w.Encode());
        var search = Assert.IsType<LdapSearchRequestContracts>(message.Operation);
        Assert.Equal(SearchScope.WholeSubtree, search.Scope);
        var and = Assert.IsType<AndFilter>(search.Filter);
        Assert.Equal(3, and.Filters.Count);
        Assert.IsType<NotFilter>(and.Filters[2]);
        Assert.Equal(new[] { "uid", "mail" }, search.Attributes);
        Assert.Equal(50, LdapCodecProtocol.ReadPaging(message.Controls)!.Size);
    }

    [Fact]
    public void Encodes_entries_that_decode_back()
    {
        var bytes = LdapCodecProtocol.SearchEntry(5, new LdapSearchResultEntryContracts("uid=alice,dc=nexid",
            [new("mail", ["alice@example.com"]), new("memberOf", ["cn=a,dc=nexid", "cn=b,dc=nexid"])]));
        var r = new AsnReader(bytes, AsnEncodingRules.BER).ReadSequence();
        Assert.True(r.TryReadInt32(out var id) && id == 5);
        var entry = r.ReadSequence(App(4, true));
        Assert.Equal("uid=alice,dc=nexid", Encoding.UTF8.GetString(entry.ReadOctetString()));
        var attrs = entry.ReadSequence();
        attrs.ReadSequence();
        var second = attrs.ReadSequence();
        Assert.Equal("memberOf", Encoding.UTF8.GetString(second.ReadOctetString()));
        var values = second.ReadSetOf(skipSortOrderValidation: true);
        Assert.Equal("cn=a,dc=nexid", Encoding.UTF8.GetString(values.ReadOctetString()));
    }

    [Fact]
    public void Write_operations_are_refused_with_the_matching_response_tag()
    {
        var bytes = LdapCodecProtocol.Refusal(9, 6)!;
        var r = new AsnReader(bytes, AsnEncodingRules.BER).ReadSequence();
        r.ReadInteger();
        Assert.Equal(App(7, true), r.PeekTag());
        Assert.Null(LdapCodecProtocol.Refusal(9, 99));
    }

    [Fact]
    public async Task Framing_reads_long_form_lengths()
    {
        var payload = new byte[300];
        var pdu = new byte[] { 0x30, 0x82, 0x01, 0x2C }.Concat(payload).ToArray();
        using var stream = new MemoryStream(pdu);
        var read = await LdapFramingProtocol.ReadPduAsync(stream, 1024, TestContext.Current.CancellationToken);
        Assert.Equal(pdu.Length, read!.Length);
        Assert.Null(await LdapFramingProtocol.ReadPduAsync(stream, 1024, TestContext.Current.CancellationToken));
    }
}
