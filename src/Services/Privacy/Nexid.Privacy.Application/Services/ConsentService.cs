using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.SharedKernel;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Services;

/// <summary>
/// Processing purposes and per-purpose consent. Every answer is kept with the purpose version, the time, where it was
/// given and the address it came from; withdrawing is as easy as granting (GDPR art. 7(3)). Each answer is audited, so it
/// also reaches SIEM webhooks (<c>privacy.consent.granted</c> / <c>privacy.consent.withdrawn</c>).
/// </summary>
public sealed partial class ConsentService(IPrivacyDbContextAbstractions db, IClientContextAbstractions client, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<IReadOnlyList<ConsentPurposeViewContracts>> PurposesAsync(bool includeInactive, CancellationToken ct) =>
        (await db.Purposes.AsNoTracking().Where(p => includeInactive || p.Active).OrderBy(p => p.Name).ToListAsync(ct)).Select(View).ToList();

    public async Task<ConsentPurposeViewContracts> CreateAsync(ConsentPurposeInputContracts input, CancellationToken ct)
    {
        var key = Validate(input);
        if (await db.Purposes.AnyAsync(p => p.Key == key, ct)) throw new ConflictExceptionDomain("A purpose with this key already exists.", "purpose_exists");
        var now = time.GetUtcNow();
        var purpose = new ConsentPurpose
        {
            Key = key, Name = input.Name.Trim(), Description = input.Description.Trim(), LegalBasis = input.LegalBasis, AskAtSignIn = input.AskAtSignIn,
            CreatedAt = now, UpdatedAt = now,
        };
        db.Purposes.Add(purpose);
        audit.Enqueue(new AuditEntryAuditing("admin.privacy.purpose_created") { TargetType = "purpose", TargetId = key, Data = new { basis = input.LegalBasis.ToString() } });
        await db.SaveChangesAsync(ct);
        return View(purpose);
    }

    public async Task<ConsentPurposeViewContracts> UpdateAsync(Guid id, ConsentPurposeInputContracts input, CancellationToken ct)
    {
        var purpose = await db.Purposes.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundExceptionDomain("Purpose");
        Validate(input with { Key = purpose.Key });
        var basisChanged = purpose.LegalBasis != input.LegalBasis;
        purpose.Name = input.Name.Trim();
        purpose.Description = input.Description.Trim();
        purpose.LegalBasis = input.LegalBasis;
        purpose.AskAtSignIn = input.AskAtSignIn;
        purpose.Active = true;
        if (input.RequireNewConsent || basisChanged) purpose.Version++;
        purpose.UpdatedAt = time.GetUtcNow();
        audit.Enqueue(new AuditEntryAuditing("admin.privacy.purpose_updated") { TargetType = "purpose", TargetId = purpose.Key, Data = new { purpose.Version } });
        await db.SaveChangesAsync(ct);
        return View(purpose);
    }

    /// <summary>Retires a purpose: it is no longer shown or asked for; its consent records stay as evidence.</summary>
    public async Task RetireAsync(Guid id, CancellationToken ct)
    {
        var purpose = await db.Purposes.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundExceptionDomain("Purpose");
        purpose.Active = false;
        purpose.UpdatedAt = time.GetUtcNow();
        audit.Enqueue(new AuditEntryAuditing("admin.privacy.purpose_retired") { TargetType = "purpose", TargetId = purpose.Key });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MyConsentViewContracts>> MineAsync(Guid userId, CancellationToken ct)
    {
        var purposes = await db.Purposes.AsNoTracking().Where(p => p.Active).OrderBy(p => p.Name).ToListAsync(ct);
        var latest = await LatestAsync(userId, ct);
        return purposes.Select(p =>
        {
            var r = latest.GetValueOrDefault(p.Id);
            return new MyConsentViewContracts(View(p), r?.Granted, r?.RecordedAt, r is not null && r.PurposeVersion == p.Version);
        }).ToList();
    }

    /// <summary>Consent purposes to ask about after sign-in: never answered, or answered for an older version.</summary>
    public async Task<IReadOnlyList<ConsentPurposeViewContracts>> PendingAsync(Guid userId, CancellationToken ct)
    {
        var latest = await LatestAsync(userId, ct);
        return (await db.Purposes.AsNoTracking().Where(p => p.Active && p.AskAtSignIn && p.LegalBasis == ConsentLegalBasis.Consent).OrderBy(p => p.Name).ToListAsync(ct))
            .Where(p => latest.GetValueOrDefault(p.Id) is not { } r || r.PurposeVersion != p.Version)
            .Select(View).ToList();
    }

    public async Task RecordAsync(Guid userId, ConsentChoicesInputContracts input, CancellationToken ct)
    {
        var source = input.Source is "sign-in" ? "sign-in" : "account";
        var keys = input.Choices.Select(c => c.Key).Distinct().ToList();
        var purposes = await db.Purposes.Where(p => p.Active && keys.Contains(p.Key)).ToDictionaryAsync(p => p.Key, ct);
        var unknown = keys.Where(k => !purposes.ContainsKey(k)).ToList();
        if (unknown.Count > 0) throw new DomainValidationExceptionDomain($"Unknown purpose: {string.Join(", ", unknown)}.");
        var now = time.GetUtcNow();
        foreach (var choice in input.Choices.DistinctBy(c => c.Key))
        {
            var p = purposes[choice.Key];
            if (p.LegalBasis != ConsentLegalBasis.Consent)
                throw new DomainValidationExceptionDomain($"'{p.Name}' is not based on consent and cannot be granted or withdrawn.");
            db.Records.Add(new ConsentRecord
            {
                UserId = userId, PurposeId = p.Id, PurposeKey = p.Key, PurposeVersion = p.Version, Granted = choice.Granted, Source = source, RecordedAt = now,
                IpAddress = Truncate(client.IpAddress, 64), UserAgent = Truncate(client.UserAgent, 256),
            });
            audit.Enqueue(new AuditEntryAuditing(choice.Granted ? "privacy.consent.granted" : "privacy.consent.withdrawn")
            {
                ActorType = "user", ActorId = userId.ToString(), TargetType = "user", TargetId = userId.ToString(),
                Data = new { purpose = p.Key, version = p.Version, source },
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ConsentRecordViewContracts>> HistoryAsync(Guid userId, CancellationToken ct) =>
        await db.Records.AsNoTracking().Where(r => r.UserId == userId).OrderByDescending(r => r.RecordedAt)
            .Select(r => new ConsentRecordViewContracts(r.PurposeKey, r.PurposeVersion, r.Granted, r.Source, r.RecordedAt, r.IpAddress)).ToListAsync(ct);

    public async Task<IReadOnlyList<ConsentSummaryViewContracts>> SummaryAsync(CancellationToken ct)
    {
        var purposes = await db.Purposes.AsNoTracking().Where(p => p.Active).OrderBy(p => p.Name).ToListAsync(ct);
        var rows = await db.Records.AsNoTracking().Select(r => new { r.UserId, r.PurposeId, r.PurposeVersion, r.Granted, r.RecordedAt }).ToListAsync(ct);
        var current = rows.GroupBy(r => (r.UserId, r.PurposeId)).Select(g => g.MaxBy(r => r.RecordedAt)!).ToList();
        return purposes.Select(p =>
        {
            var answers = current.Where(r => r.PurposeId == p.Id && r.PurposeVersion == p.Version).ToList();
            return new ConsentSummaryViewContracts(p.Key, p.Name, p.Version, answers.Count(a => a.Granted), answers.Count(a => !a.Granted));
        }).ToList();
    }

    private async Task<Dictionary<Guid, ConsentRecord>> LatestAsync(Guid userId, CancellationToken ct) =>
        (await db.Records.AsNoTracking().Where(r => r.UserId == userId).ToListAsync(ct))
            .GroupBy(r => r.PurposeId).ToDictionary(g => g.Key, g => g.MaxBy(r => r.RecordedAt)!);

    private static string Validate(ConsentPurposeInputContracts input)
    {
        var key = (input.Key ?? string.Empty).Trim().ToLowerInvariant();
        if (!KeyPattern().IsMatch(key)) throw new DomainValidationExceptionDomain("The key uses lower-case letters, digits, '.', '-' and '_' (2–63 characters), e.g. marketing.email.");
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 120) throw new DomainValidationExceptionDomain("A name of up to 120 characters is required.");
        if (string.IsNullOrWhiteSpace(input.Description) || input.Description.Trim().Length > 2000)
            throw new DomainValidationExceptionDomain("Describe the purpose in up to 2000 characters: what is processed, why, and who receives it.");
        if (!Enum.IsDefined(input.LegalBasis)) throw new DomainValidationExceptionDomain("Unknown legal basis.");
        return key;
    }

    private static ConsentPurposeViewContracts View(ConsentPurpose p) =>
        new(p.Id, p.Key, p.Name, p.Description, p.LegalBasis, p.Version, p.AskAtSignIn, p.Active, p.UpdatedAt);

    private static string? Truncate(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];

    [GeneratedRegex("^[a-z][a-z0-9_.-]{1,62}$")]
    private static partial Regex KeyPattern();
}
