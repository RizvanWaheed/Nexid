using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Application.Contracts;

public sealed record AppInputContracts(string DisplayName, string? Description, AppProtocolDomain Protocol);
