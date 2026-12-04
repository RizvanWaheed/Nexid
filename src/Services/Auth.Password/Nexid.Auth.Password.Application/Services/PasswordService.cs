using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Auth.Password.Application.Abstractions;
using Nexid.Auth.Password.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Services;

/// <summary>Hash storage, verification with per-tenant lockout, and password changes.</summary>
public sealed class PasswordService(IPasswordDbContextAbstractions db, IPasswordHasher<PasswordCredential> hasher, PasswordPolicyValidatorServices validator, TimeProvider time)
{
    private static readonly PasswordCredential Dummy = new() { Hash = string.Empty };

    public async Task<PasswordCheckServices> VerifyAsync(Guid userId, string password, PasswordPolicyDomain policy, CancellationToken ct)
    {
        var credential = await db.Credentials.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (credential is null)
        {
            EqualiseTiming(password);
            return PasswordCheckServices.NoPassword;
        }

        var now = time.GetUtcNow();
        if (credential.LockoutEnd > now) return PasswordCheckServices.LockedOut;

        var result = hasher.VerifyHashedPassword(credential, credential.Hash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            credential.FailedAttempts++;
            if (credential.FailedAttempts >= Math.Max(1, policy.MaxFailedAttempts))
            {
                credential.LockoutEnd = now.AddMinutes(Math.Max(1, policy.LockoutMinutes));
                credential.FailedAttempts = 0;
            }
            await db.SaveChangesAsync(ct);
            return PasswordCheckServices.Invalid;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded) credential.Hash = hasher.HashPassword(credential, password);
        credential.FailedAttempts = 0;
        credential.LockoutEnd = null;
        await db.SaveChangesAsync(ct);
        return PasswordCheckServices.Valid;
    }

    /// <summary>Hashes a password of comparable cost so unknown accounts take as long as known ones.</summary>
    public void EqualiseTiming(string password) => hasher.HashPassword(Dummy, password);

    public async Task SetAsync(UserDtoContracts user, string password, TenantInfoTenancy tenant, CancellationToken ct)
    {
        if (user.Source == IdentitySourceDomain.Ldap) throw new ConflictExceptionDomain("This password is managed by the corporate directory.");
        await validator.ValidateAsync(password, tenant.PasswordPolicy, user.UserName, user.Email, ct);
        var credential = await db.Credentials.FirstOrDefaultAsync(c => c.UserId == user.Id, ct);
        if (credential is null)
        {
            credential = new PasswordCredential { UserId = user.Id, TenantId = user.TenantId, Hash = string.Empty };
            db.Credentials.Add(credential);
        }
        credential.Hash = hasher.HashPassword(credential, password);
        credential.ChangedAt = time.GetUtcNow();
        credential.FailedAttempts = 0;
        credential.LockoutEnd = null;
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => db.Credentials.AnyAsync(c => c.UserId == userId, ct);

    public async Task UnlockAsync(Guid userId, CancellationToken ct) =>
        await db.Credentials.Where(c => c.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.LockoutEnd, (DateTimeOffset?)null).SetProperty(c => c.FailedAttempts, 0), ct);
}
