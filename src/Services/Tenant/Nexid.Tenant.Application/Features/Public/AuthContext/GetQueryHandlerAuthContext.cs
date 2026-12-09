using System.Text.Json;
using Microsoft.Extensions.Logging;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Common.Deployment;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Services;
using static Nexid.Tenant.Application.Features.Public.AuthContextSupportPublic;

namespace Nexid.Tenant.Application.Features.Public.AuthContext;

/// <summary>Handles <see cref="GetQueryAuthContext"/> (GET <c>/api/auth/context</c>: Get context).</summary>
public sealed class GetQueryHandlerAuthContext(ITenantContextTenancy tc, ICurrentUserSecurity me, IAppRegistryClientClientContracts apps, IFederationClientClientContracts federation, ILdapClientClientContracts ldap, IInternalJsonClientClientContracts fanout, DeployedModulesDeployment modules, ILoggerFactory loggers, DomainRouteService domainRoutes) : IQueryHandlerCqrs<GetQueryAuthContext, AuthContextResponseContracts>
{
    public async Task<AuthContextResponseContracts> HandleAsync(GetQueryAuthContext query, CancellationToken ct)
    {
        var returnUrl = query.ReturnUrl;
        var tenant = tc.Require();
        var logger = loggers.CreateLogger("Nexid.Tenant.AuthContext");
        var target = ReturnUrlParserServices.Parse(returnUrl);

        var appTask = target switch
        {
            { ApplicationId: Guid id } => Degrade(apps.GetAsync(id, ct), null, ServiceNames.AppRegistry, logger),
            { Protocol: AppProtocolDomain p, ProtocolKey: { } key } => Degrade(apps.GetByProtocolKeyAsync(p, key, ct), null, ServiceNames.AppRegistry, logger),
            _ => Task.FromResult<ApplicationInfoDtoContracts?>(null),
        };
        // Sign-in methods whose module is not deployed (Nexid:Modules) are not offered and not asked.
        var socialTask = modules.IsDeployed(ServiceNames.Federation)
            ? Degrade(federation.GetPublicProvidersAsync(ct), [], ServiceNames.Federation, logger)
            : Task.FromResult<IReadOnlyList<PublicProviderDtoContracts>>([]);
        var ldapTask = tenant.Limits.LdapConnectors && modules.IsDeployed(ServiceNames.Ldap)
            ? Degrade(ldap.IsEnabledAsync(ct), false, ServiceNames.Ldap, logger) : Task.FromResult(false);
        var samlTask = tenant.Limits.FederationConnectors && modules.IsDeployed(ServiceNames.Saml)
            ? Degrade(fanout.GetAsync(ServiceNames.Saml, "internal/login-options", ct), null, ServiceNames.Saml, logger)
            : Task.FromResult<JsonElement?>(null);
        var kerberosTask = tenant.Limits.FederationConnectors && modules.IsDeployed(ServiceNames.Kerberos)
            ? Degrade(fanout.GetAsync(ServiceNames.Kerberos, "internal/login-options", ct), null, ServiceNames.Kerberos, logger)
            : Task.FromResult<JsonElement?>(null);
        var biometricTask = modules.IsDeployed(ServiceNames.Biometric)
            ? Degrade(fanout.GetAsync(ServiceNames.Biometric, "internal/login-options", ct), null, ServiceNames.Biometric, logger)
            : Task.FromResult<JsonElement?>(null);
        await Task.WhenAll(appTask, socialTask, ldapTask, samlTask, kerberosTask, biometricTask);

        var application = await appTask;
        var allowed = application?.AllowedLoginMethods ?? LoginMethodsDomain.All;
        var providers = (await socialTask)
            .Where(p => p.IsFederation ? tenant.Limits.FederationConnectors && allowed.HasFlag(LoginMethodsDomain.Federation) : allowed.HasFlag(LoginMethodsDomain.Social))
            .Select(p => new LoginProviderViewContracts(p.Id, p.DisplayName, p.Kind, $"/api/auth/external/{p.Id}"))
            .ToList();
        if (allowed.HasFlag(LoginMethodsDomain.Federation) && await samlTask is { ValueKind: JsonValueKind.Array } saml)
        {
            foreach (var idp in saml.EnumerateArray())
            {
                var id = idp.GetProperty("id").GetGuid();
                providers.Add(new LoginProviderViewContracts(id, idp.GetProperty("displayName").GetString() ?? "SAML", "saml", $"/api/auth/saml/{id}"));
            }
        }
        var kerberos = allowed.HasFlag(LoginMethodsDomain.Kerberos) && await kerberosTask is { ValueKind: JsonValueKind.Object } k
                       && k.TryGetProperty("enabled", out var enabled) && enabled.GetBoolean();
        var ldapEnabled = await ldapTask && allowed.HasFlag(LoginMethodsDomain.Ldap);
        var biometric = allowed.HasFlag(LoginMethodsDomain.Biometric) ? BiometricLogin(await biometricTask) : null;
        var policy = tenant.PasswordPolicy;
        var signIn = tenant.SignInMethods;
        var email = allowed.HasFlag(LoginMethodsDomain.EmailLink) && modules.IsDeployed(ServiceNames.Otp) && signIn.AnyPasswordless
            ? new EmailLoginViewContracts(signIn.MagicLinks, signIn.EmailCodes) : null;
        var domainRouting = tenant.Limits.FederationConnectors && await Degrade(domainRoutes.AnyActiveAsync(ct), false, ServiceNames.Tenant, logger);

        return new AuthContextResponseContracts(
            new AuthTenantViewContracts(tenant.Id, tenant.Slug, tenant.Name),
            tenant.Branding,
            new LoginMethodsViewContracts(allowed.HasFlag(LoginMethodsDomain.Password) || ldapEnabled,
                allowed.HasFlag(LoginMethodsDomain.Passkey) && modules.IsDeployed(ServiceNames.Passkey), ldapEnabled, kerberos, providers, biometric,
                email, domainRouting),
            tenant.Registration.SelfRegistrationEnabled,
            new PasswordPolicyViewContracts(policy.MinLength, policy.RequireUppercase, policy.RequireLowercase, policy.RequireDigit, policy.RequireSymbol, policy.HibpEnabled),
            application is null ? null : new AuthApplicationViewContracts(application.DisplayName, application.LogoUrl, application.MfaPolicy == MfaPolicyModeDomain.Required),
            me.IsUser && me.TenantId == tenant.Id,
            new AuthLocalizationViewContracts(tenant.Languages.Resolve(tenant.Languages.DefaultLocale), tenant.Languages.Effective()));
    }

    /// <summary>The biometric service's <c>internal/login-options</c>: <c>{ enabled, verify, identify, modalities[], identifyModalities[] }</c>.</summary>
    private static BiometricLoginViewContracts? BiometricLogin(JsonElement? options)
    {
        if (options is not { ValueKind: JsonValueKind.Object } o || !o.TryGetProperty("enabled", out var enabled) || !enabled.GetBoolean()) return null;
        static IReadOnlyList<string> Strings(JsonElement o, string name) =>
            o.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Array ? a.EnumerateArray().Select(x => x.GetString() ?? string.Empty).Where(x => x.Length > 0).ToList() : [];
        var modalities = Strings(o, "modalities");
        var verify = o.TryGetProperty("verify", out var v) && v.GetBoolean();
        var identify = o.TryGetProperty("identify", out var i) && i.GetBoolean();
        return modalities.Count == 0 || (!verify && !identify) ? null : new BiometricLoginViewContracts(modalities, verify, identify, Strings(o, "identifyModalities"));
    }
}
