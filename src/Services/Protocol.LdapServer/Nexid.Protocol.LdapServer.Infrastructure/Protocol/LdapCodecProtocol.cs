using System.Formats.Asn1;
using System.Text;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;
using Nexid.Protocol.LdapServer.Domain.Filters;

namespace Nexid.Protocol.LdapServer.Infrastructure.Protocol;

/// <summary>RFC 4511 BER encoding over System.Formats.Asn1 (definite lengths only, as the RFC requires).</summary>
public static class LdapCodecProtocol
{
    public const int MaxFilterDepth = 32;
    public const string NoticeOfDisconnection = "1.3.6.1.4.1.1466.20036";

    private static Asn1Tag App(int n, bool constructed) => new(TagClass.Application, n, constructed);
    private static Asn1Tag Ctx(int n, bool constructed = false) => new(TagClass.ContextSpecific, n, constructed);
    private static string Str(AsnReader r, Asn1Tag? tag = null) => Encoding.UTF8.GetString(r.ReadOctetString(tag));
    private static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s);

    // ---------- decoding ----------

    public static LdapMessageContracts Decode(ReadOnlyMemory<byte> pdu)
    {
        try
        {
            var outer = new AsnReader(pdu, AsnEncodingRules.BER);
            var msg = outer.ReadSequence();
            outer.ThrowIfNotEmpty();
            if (!msg.TryReadInt32(out var id) || id < 0) throw new LdapProtocolExceptionProtocol("Invalid message id.");
            var tag = msg.PeekTag();
            if (tag.TagClass != TagClass.Application) throw new LdapProtocolExceptionProtocol("Expected a protocol operation.");
            object op = tag.TagValue switch
            {
                0 => ReadBind(msg),
                2 => ReadUnbind(msg),
                3 => ReadSearch(msg),
                14 => ReadCompare(msg),
                16 => new LdapAbandonRequestContracts(ReadAbandon(msg)),
                23 => ReadExtended(msg),
                var n => Skip(msg, n),
            };
            var controls = new List<LdapControlContracts>();
            if (msg.HasData && msg.PeekTag().HasSameClassAndValue(Ctx(0, true)))
            {
                var seq = msg.ReadSequence(Ctx(0, true));
                while (seq.HasData)
                {
                    var c = seq.ReadSequence();
                    var oid = Str(c);
                    var critical = c.HasData && c.PeekTag().HasSameClassAndValue(Asn1Tag.Boolean) && c.ReadBoolean();
                    var value = c.HasData ? c.ReadOctetString() : null;
                    controls.Add(new LdapControlContracts(oid, critical, value));
                }
            }
            return new LdapMessageContracts(id, op, controls);
        }
        catch (AsnContentException ex)
        {
            throw new LdapProtocolExceptionProtocol("Malformed LDAP message.", ex);
        }
    }

    private static LdapUnsupportedRequestContracts Skip(AsnReader msg, int tag)
    {
        msg.ReadEncodedValue();
        return new LdapUnsupportedRequestContracts(tag);
    }

    private static LdapUnbindRequestContracts ReadUnbind(AsnReader msg)
    {
        msg.ReadNull(App(2, false));
        return new LdapUnbindRequestContracts();
    }

    private static int ReadAbandon(AsnReader msg) => msg.TryReadInt32(out var id, App(16, false)) ? id : throw new LdapProtocolExceptionProtocol("Invalid abandon.");

    private static LdapBindRequestContracts ReadBind(AsnReader msg)
    {
        var s = msg.ReadSequence(App(0, true));
        var version = s.TryReadInt32(out var v) ? v : 0;
        var name = Str(s);
        var auth = s.PeekTag();
        if (auth.HasSameClassAndValue(Ctx(0))) return new LdapBindRequestContracts(version, name, Str(s, Ctx(0)), null);
        if (auth.HasSameClassAndValue(Ctx(3, true)))
        {
            var sasl = s.ReadSequence(Ctx(3, true));
            return new LdapBindRequestContracts(version, name, null, Str(sasl));
        }
        throw new LdapProtocolExceptionProtocol("Unknown authentication choice.");
    }

    private static LdapSearchRequestContracts ReadSearch(AsnReader msg)
    {
        var s = msg.ReadSequence(App(3, true));
        var baseDn = Str(s);
        var scope = s.ReadEnumeratedValue<SearchScope>();
        s.ReadEnumeratedBytes(); // derefAliases: no aliases in the virtual directory
        var sizeLimit = s.TryReadInt32(out var sl) ? sl : 0;
        var timeLimit = s.TryReadInt32(out var tl) ? tl : 0;
        var typesOnly = s.ReadBoolean();
        var filter = ReadFilter(s, 0);
        var attrs = new List<string>();
        var list = s.ReadSequence();
        while (list.HasData) attrs.Add(Str(list));
        if (!Enum.IsDefined(scope)) throw new LdapProtocolExceptionProtocol("Invalid scope.");
        return new LdapSearchRequestContracts(baseDn, scope, sizeLimit, timeLimit, typesOnly, filter, attrs);
    }

    private static LdapFilter ReadFilter(AsnReader r, int depth)
    {
        if (depth > MaxFilterDepth) throw new LdapProtocolExceptionProtocol("Filter nesting too deep.");
        var tag = r.PeekTag();
        if (tag.TagClass != TagClass.ContextSpecific) throw new LdapProtocolExceptionProtocol("Invalid filter.");
        switch (tag.TagValue)
        {
            case 0 or 1:
            {
                var set = r.ReadSetOf(true, Ctx(tag.TagValue, true));
                var items = new List<LdapFilter>();
                while (set.HasData) items.Add(ReadFilter(set, depth + 1));
                return tag.TagValue == 0 ? new AndFilter(items) : new OrFilter(items);
            }
            case 2:
            {
                var inner = r.ReadSequence(Ctx(2, true));
                var f = ReadFilter(inner, depth + 1);
                inner.ThrowIfNotEmpty();
                return new NotFilter(f);
            }
            case 3 or 5 or 6 or 8:
            {
                var ava = r.ReadSequence(Ctx(tag.TagValue, true));
                var attribute = Str(ava);
                var value = Str(ava);
                return tag.TagValue switch
                {
                    3 => new EqualityFilter(attribute, value),
                    5 => new OrderingFilter(attribute, value, GreaterOrEqual: true),
                    6 => new OrderingFilter(attribute, value, GreaterOrEqual: false),
                    _ => new ApproxFilter(attribute, value),
                };
            }
            case 4:
            {
                var sub = r.ReadSequence(Ctx(4, true));
                var attribute = Str(sub);
                var parts = sub.ReadSequence();
                string? initial = null, final = null;
                var any = new List<string>();
                while (parts.HasData)
                {
                    var p = parts.PeekTag();
                    var text = Str(parts, Ctx(p.TagValue));
                    switch (p.TagValue)
                    {
                        case 0: initial = text; break;
                        case 1: any.Add(text); break;
                        case 2: final = text; break;
                        default: throw new LdapProtocolExceptionProtocol("Invalid substring.");
                    }
                }
                return new SubstringFilter(attribute, initial, any, final);
            }
            case 7:
                return new PresentFilter(Str(r, Ctx(7)));
            case 9:
            {
                var ext = r.ReadSequence(Ctx(9, true));
                string? rule = null, type = null, value = null;
                var dnAttributes = false;
                while (ext.HasData)
                {
                    var p = ext.PeekTag();
                    switch (p.TagValue)
                    {
                        case 1: rule = Str(ext, Ctx(1)); break;
                        case 2: type = Str(ext, Ctx(2)); break;
                        case 3: value = Str(ext, Ctx(3)); break;
                        case 4: dnAttributes = ext.ReadBoolean(Ctx(4)); break;
                        default: throw new LdapProtocolExceptionProtocol("Invalid extensible match.");
                    }
                }
                return new ExtensibleFilter(rule, type, value ?? throw new LdapProtocolExceptionProtocol("Extensible match without value."), dnAttributes);
            }
            default:
                throw new LdapProtocolExceptionProtocol("Unknown filter type.");
        }
    }

    private static LdapCompareRequestContracts ReadCompare(AsnReader msg)
    {
        var s = msg.ReadSequence(App(14, true));
        var dn = Str(s);
        var ava = s.ReadSequence();
        return new LdapCompareRequestContracts(dn, Str(ava), Str(ava));
    }

    private static LdapExtendedRequestContracts ReadExtended(AsnReader msg)
    {
        var s = msg.ReadSequence(App(23, true));
        var oid = Str(s, Ctx(0));
        var value = s.HasData ? s.ReadOctetString(Ctx(1)) : null;
        return new LdapExtendedRequestContracts(oid, value);
    }

    /// <summary>Decodes the RFC 2696 control value.</summary>
    public static LdapPagedControlContracts? ReadPaging(IReadOnlyList<LdapControlContracts> controls)
    {
        var control = controls.FirstOrDefault(c => c.Oid == LdapControlContracts.PagedResults);
        if (control?.Value is null) return null;
        try
        {
            var r = new AsnReader(control.Value, AsnEncodingRules.BER).ReadSequence();
            var size = r.TryReadInt32(out var s) ? s : 0;
            return new LdapPagedControlContracts(size, r.ReadOctetString());
        }
        catch (AsnContentException ex)
        {
            throw new LdapProtocolExceptionProtocol("Malformed paged results control.", ex);
        }
    }

    // ---------- encoding ----------

    private static byte[] Message(int messageId, Action<AsnWriter> op, IReadOnlyList<LdapControlContracts>? controls = null)
    {
        var w = new AsnWriter(AsnEncodingRules.BER);
        using (w.PushSequence())
        {
            w.WriteInteger(messageId);
            op(w);
            if (controls is { Count: > 0 })
            {
                using (w.PushSequence(Ctx(0, true)))
                {
                    foreach (var c in controls)
                    {
                        using (w.PushSequence())
                        {
                            w.WriteOctetString(Utf8(c.Oid));
                            if (c.Critical) w.WriteBoolean(true);
                            if (c.Value is not null) w.WriteOctetString(c.Value);
                        }
                    }
                }
            }
        }
        return w.Encode();
    }

    private static void Result(AsnWriter w, LdapOperationResultContracts r)
    {
        w.WriteEnumeratedValue(r.Code);
        w.WriteOctetString(Utf8(r.MatchedDn));
        w.WriteOctetString(Utf8(r.Message));
    }

    public static byte[] BindResponse(int id, LdapOperationResultContracts r) => Message(id, w =>
    {
        using (w.PushSequence(App(1, true))) Result(w, r);
    });

    public static byte[] SearchEntry(int id, LdapSearchResultEntryContracts e) => Message(id, w =>
    {
        using (w.PushSequence(App(4, true)))
        {
            w.WriteOctetString(Utf8(e.Dn));
            using (w.PushSequence())
            {
                foreach (var (name, values) in e.Attributes)
                {
                    using (w.PushSequence())
                    {
                        w.WriteOctetString(Utf8(name));
                        using (w.PushSetOf())
                            foreach (var v in values) w.WriteOctetString(Utf8(v));
                    }
                }
            }
        }
    });

    public static byte[] SearchDone(int id, LdapOperationResultContracts r, byte[]? pagingCookie) => Message(id, w =>
    {
        using (w.PushSequence(App(5, true))) Result(w, r);
    }, pagingCookie is null ? null : [new LdapControlContracts(LdapControlContracts.PagedResults, false, PagingValue(pagingCookie))]);

    private static byte[] PagingValue(byte[] cookie)
    {
        var w = new AsnWriter(AsnEncodingRules.BER);
        using (w.PushSequence())
        {
            w.WriteInteger(0); // size estimate unknown
            w.WriteOctetString(cookie);
        }
        return w.Encode();
    }

    public static byte[] CompareResponse(int id, LdapOperationResultContracts r) => Message(id, w =>
    {
        using (w.PushSequence(App(15, true))) Result(w, r);
    });

    public static byte[] ExtendedResponse(int id, LdapExtendedResponseContracts r) => Message(id, w =>
    {
        using (w.PushSequence(App(24, true)))
        {
            Result(w, r.Result);
            if (r.Name is not null) w.WriteOctetString(Utf8(r.Name), Ctx(10));
            if (r.Value is not null) w.WriteOctetString(r.Value, Ctx(11));
        }
    });

    /// <summary>Response for an operation the read-only server refuses (modify 6→7, add 8→9, delete 10→11, modDN 12→13).</summary>
    public static byte[]? Refusal(int id, int requestTag) => requestTag is 6 or 8 or 10 or 12
        ? Message(id, w =>
        {
            using (w.PushSequence(App(requestTag + 1, true)))
                Result(w, LdapOperationResultContracts.Error(LdapResultCode.UnwillingToPerform, "This directory is read-only."));
        })
        : null;

    public static byte[] Disconnection(string message) =>
        ExtendedResponse(0, new LdapExtendedResponseContracts(LdapOperationResultContracts.Error(LdapResultCode.ProtocolError, message), NoticeOfDisconnection, null));
}
