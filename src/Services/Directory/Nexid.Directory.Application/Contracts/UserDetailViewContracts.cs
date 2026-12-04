using Nexid.Auth.Contracts;

namespace Nexid.Directory.Application.Contracts;

public sealed record UserDetailViewContracts(UserDtoContracts Profile, DateTimeOffset? StatusChangedAt, DateTimeOffset? TermsAcceptedAt, string? PrivacyPolicyVersion,
    UserBriefDtoContracts? Manager, IReadOnlyList<GroupMembershipViewContracts> Groups);
