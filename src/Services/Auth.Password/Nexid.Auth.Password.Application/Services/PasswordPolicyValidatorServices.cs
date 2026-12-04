using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Password.Application.Abstractions;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Services;

/// <summary>Tenant password policy (length, character classes, identity terms) plus the per-tenant HIBP check.</summary>
public sealed class PasswordPolicyValidatorServices(IHibpClientAbstractions hibp, IOptions<NexidOptions> options)
{
    public async Task ValidateAsync(string? password, PasswordPolicyDomain policy, string? userName, string? email, CancellationToken ct)
    {
        password ??= string.Empty;
        var errors = new List<string>();
        if (password.Length < policy.MinLength) errors.Add($"Passwords must be at least {policy.MinLength} characters.");
        if (password.Length > 512) errors.Add("Passwords must be at most 512 characters.");
        if (policy.RequireUppercase && !password.Any(char.IsUpper)) errors.Add("Passwords must contain an uppercase letter.");
        if (policy.RequireLowercase && !password.Any(char.IsLower)) errors.Add("Passwords must contain a lowercase letter.");
        if (policy.RequireDigit && !password.Any(char.IsDigit)) errors.Add("Passwords must contain a digit.");
        if (policy.RequireSymbol && password.All(char.IsLetterOrDigit)) errors.Add("Passwords must contain a symbol.");
        foreach (var term in new[] { userName, email?.Split('@')[0] })
        {
            if (term is { Length: >= 4 } && password.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("Passwords must not contain your user name or e-mail.");
                break;
            }
        }

        if (errors.Count == 0 && policy.HibpEnabled)
        {
            var count = await hibp.GetBreachCountAsync(password, ct);
            if (count is null && options.Value.HibpFailClosed)
                errors.Add("The password could not be checked against breach data. Try again shortly.");
            else if (count >= Math.Max(1, policy.HibpMinBreachCount))
                errors.Add($"This password appears in {count:N0} known data breaches. Choose a different password.");
        }

        if (errors.Count > 0)
            throw new DomainValidationExceptionDomain(string.Join(" ", errors), new Dictionary<string, string[]> { ["password"] = [.. errors] });
    }
}
