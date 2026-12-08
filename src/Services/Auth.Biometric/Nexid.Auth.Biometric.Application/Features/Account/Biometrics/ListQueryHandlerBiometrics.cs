using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Security;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Account.Biometrics;

/// <summary>Handles <see cref="ListQueryBiometrics"/>. Template counts come from the modality services (a failing one shows 0).</summary>
public sealed class ListQueryHandlerBiometrics([FromKeyedServices(DataSourcesCqrs.Read)] IBiometricAuthDbContextAbstractions db, ICurrentUserSecurity user,
    LoginPolicyService policies, IModalityClientAbstractions modalities) : IQueryHandlerCqrs<ListQueryBiometrics, AccountBiometricsViewContracts>
{
    public async Task<AccountBiometricsViewContracts> HandleAsync(ListQueryBiometrics query, CancellationToken ct)
    {
        var (policy, _) = await policies.GetAsync(ct);
        var usable = policies.Usable(policy);
        var mine = await db.Factors.AsNoTracking().Where(f => f.UserId == user.UserId).ToListAsync(ct);
        var shown = usable.Union(mine.Select(f => f.Modality)).ToList();
        var rows = await Task.WhenAll(shown.Select(async modality =>
        {
            var factor = mine.FirstOrDefault(f => f.Modality == modality);
            var count = 0;
            if (factor is not null && modalities.IsDeployed(modality))
            {
                try
                {
                    count = await modalities.ListTemplatesAsync(modality, user.UserId, ct) is { ValueKind: JsonValueKind.Array } list ? list.GetArrayLength() : 0;
                }
                catch (HttpRequestException)
                {
                    count = 0;
                }
            }
            return new AccountBiometricContracts(modality, usable.Contains(modality), factor is not null, factor?.EnrolledAt, factor?.LastUsedAt, count);
        }));
        return new AccountBiometricsViewContracts(usable.Count > 0, policy.AllowSelfEnrollment && usable.Count > 0, usable.Count > 0 && (policy.AllowPrimary || policy.AllowIdentify),
            usable.Count > 0 && policy.AllowMfa, rows);
    }
}
