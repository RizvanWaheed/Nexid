using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Application.Contracts;

public sealed record AppListItemContracts(Guid Id, string DisplayName, AppProtocolDomain Protocol, string? ProtocolKey, MfaPolicyModeDomain MfaPolicy,
    LoginMethodsDomain AllowedLoginMethods, bool RequireAssignment, bool Enabled, bool IsReferenceApp, DateTimeOffset CreatedAt);
