using Nexid.Tenant.Domain;
namespace Nexid.Tenant.Application.Contracts;

public sealed record SignupResponseContracts(SignupTenantViewContracts Tenant, string ReferenceClientId, string LoginUrl);
