using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>An organisation's rules for backchannel authentication (CIBA): on or off, how users are asked, limits.</summary>
public sealed class CibaPolicy : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }

    /// <summary>Off by default: clients cannot ask this organisation's users for approval.</summary>
    public bool Enabled { get; set; }

    /// <summary>Ask on the user's phones registered for push approval.</summary>
    public bool Push { get; set; } = true;

    /// <summary>E-mail the user a link to the approval page.</summary>
    public bool Email { get; set; } = true;

    /// <summary>Text the user a link to the approval page (to the phone confirmed for SMS codes).</summary>
    public bool Sms { get; set; }

    /// <summary>Requests can be answered in My Account › Agent approvals (always where the links lead).</summary>
    public bool Account { get; set; } = true;

    /// <summary>Clients must send a <c>binding_message</c>, shown both by the agent and on the approval screen.</summary>
    public bool RequireBindingMessage { get; set; } = true;

    /// <summary>Lifetime of a request when the client asks for none, in seconds (capped by the installation).</summary>
    public int DefaultExpirySeconds { get; set; } = 300;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
