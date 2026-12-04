namespace Nexid.Directory.Application.Contracts;

public sealed record GroupRoleViewContracts(Guid Id, Guid AppRoleId, string Role, string Application, DateTimeOffset GrantedAt);
