using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Keys;

/// <summary>Handles <see cref="RewrapCommandKeys"/>.</summary>
public sealed class RewrapCommandHandlerKeys(IBiometricDbContextAbstractions db, ITemplateProtectorAbstractions protector, OperationLogService operations,
    ILogger<RewrapCommandHandlerKeys> logger) : ICommandHandlerCqrs<RewrapCommandKeys, RewrapResultContracts>
{
    public async Task<RewrapResultContracts> HandleAsync(RewrapCommandKeys command, CancellationToken ct)
    {
        var batch = Math.Clamp(command.BatchSize, 1, 5_000);
        var active = protector.ActiveKeyId;
        var templates = await db.Templates.Where(t => t.KeyId != active).OrderBy(t => t.Id).Take(batch).ToListAsync(ct);
        int rewrapped = 0, failed = 0;
        foreach (var template in templates)
        {
            var binding = new TemplateBindingContracts(template.TenantId, template.SubjectId, template.Modality, template.Position, template.Algorithm);
            byte[]? raw = null;
            try
            {
                raw = protector.Unprotect(template.ProtectedData, binding);
                var wrapped = protector.Protect(raw, binding);
                template.Rewrap(wrapped.Data, wrapped.KeyId);
                rewrapped++;
            }
            catch (CryptographicException ex)
            {
                failed++;
                logger.LogError(ex, "Template {TemplateId} could not be rewrapped (key {KeyId})", template.Id, template.KeyId);
            }
            finally
            {
                if (raw is not null) CryptographicOperations.ZeroMemory(raw);
            }
        }
        operations.Record(BiometricOperationKindDomain.KeyRotation, command.Actor, reasonCode: $"rewrap.{rewrapped}.failed.{failed}");
        await db.SaveChangesAsync(ct);
        var remaining = await db.Templates.CountAsync(t => t.KeyId != active, ct);
        return new RewrapResultContracts(active, rewrapped, failed, remaining);
    }
}
