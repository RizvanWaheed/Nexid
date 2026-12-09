using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/sign-in-methods</c>: Update the e-mail, SMS, push and passwordless sign-in methods.</summary>
public sealed record UpdateSignInMethodsCommandTenantSettings(SignInMethodsInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
