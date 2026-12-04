using Nexid.Session.Application.Contracts;
using Nexid.Session.Domain;

namespace Nexid.Session.Application.Features.Common;

public static class SessionViewsCommon
{
    public static SessionViewContracts ToView(this UserSession s, Guid? current) =>
        new(s.Id, s.UserId, s.DisplayName, s.UserName, s.CreatedAt, s.LastSeenAt, s.ExpiresAt, s.IpAddress, s.DeviceLabel, s.UserAgent,
            s.AuthMethods, s.Persistent, s.AuthMethods.Contains("mfa"), s.Id == current);
}
