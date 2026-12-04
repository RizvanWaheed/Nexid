using Nexid.Auth.Contracts;
using Nexid.Directory.Domain;

namespace Nexid.Directory.Application.Services;

public static class UserMapperServices
{
    public static UserDtoContracts ToDto(this User u) => new(
        u.Id, u.TenantId, u.UserName, u.Email, u.EmailConfirmed, u.PhoneNumber, u.ResolveDisplayName(), u.GivenName, u.FamilyName, u.Department,
        u.JobTitle, u.Locale, u.Status, u.Source, u.SourceConnectorId, u.ExternalId, u.AdminRole, u.CreatedAt, u.LastLoginAt, u.Pseudonymized);

    public static UserBriefDtoContracts ToBrief(this User u) =>
        new(u.Id, u.UserName, u.ResolveDisplayName(), u.Email, u.Department, u.Status, u.LastLoginAt);
}
