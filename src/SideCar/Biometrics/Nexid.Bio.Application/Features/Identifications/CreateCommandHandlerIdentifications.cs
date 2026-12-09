using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Options;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Identifications;

/// <summary>Handles <see cref="CreateCommandIdentifications"/>: best score per subject above the threshold, highest first.</summary>
public sealed class CreateCommandHandlerIdentifications(
    CurrentModalityService context,
    IBiometricDbContextAbstractions db,
    CaptureProcessorService processor,
    IGalleryCacheAbstractions gallery,
    OperationLogService operations,
    IOptions<ModalityPolicyOptions> options,
    TimeProvider time) : ICommandHandlerCqrs<CreateCommandIdentifications, IdentificationResultContracts>
{
    public async Task<IdentificationResultContracts> HandleAsync(CreateCommandIdentifications command, CancellationToken ct)
    {
        var started = time.GetTimestamp();
        var capture = command.Capture;
        var max = Math.Clamp(command.MaxCandidates ?? options.Value.MaxIdentificationCandidates, 1, options.Value.MaxIdentificationCandidates);
        var outcome = await processor.ProcessAsync(capture, CapturePurposeContracts.Identification, ct);
        if (outcome.IsRejected)
            return await FinishAsync(command, MatchDecisionDomain.Rejected, outcome.Threshold, outcome.Quality, outcome.Liveness?.Score, [], 0,
                outcome.RejectionCode, outcome.RejectionReason, started, ct);

        var probeTemplate = outcome.Template!;
        var best = new Dictionary<Guid, IdentificationCandidateContracts>();
        int gallerySize;
        try
        {
            var entries = await gallery.GetAsync(db.CurrentTenantId, ct);
            gallerySize = entries.Count;
            var probe = processor.Engine.CreateProbe(probeTemplate);
            foreach (var entry in entries)
            {
                // A known finger, eye, hand or ear narrows the search to the same position.
                if (capture.Position != BiometricPositionDomain.Unspecified && entry.Position != capture.Position) continue;
                var score = probe.Score(entry.Template);
                if (score < outcome.Threshold) continue;
                if (!best.TryGetValue(entry.SubjectId, out var current) || score > current.Score)
                    best[entry.SubjectId] = new IdentificationCandidateContracts(entry.SubjectId, entry.ExternalId, entry.UserId, Math.Round(score, 4), entry.Position);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(probeTemplate);
        }

        var candidates = best.Values.OrderByDescending(c => c.Score).Take(max).ToArray();
        var decision = candidates.Length > 0 ? MatchDecisionDomain.Match : MatchDecisionDomain.NoMatch;
        return await FinishAsync(command, decision, outcome.Threshold, outcome.Quality, outcome.Liveness?.Score, candidates, gallerySize, null,
            decision == MatchDecisionDomain.Match ? null : "No enrolled subject matched above the threshold.", started, ct);
    }

    private async Task<IdentificationResultContracts> FinishAsync(CreateCommandIdentifications command, MatchDecisionDomain decision, double threshold, double quality,
        double? liveness, IReadOnlyList<IdentificationCandidateContracts> candidates, int gallerySize, string? reasonCode, string? reason, long started, CancellationToken ct)
    {
        var top = candidates.Count > 0 ? candidates[0] : null;
        operations.Record(BiometricOperationKindDomain.Identification, command.Actor, matchedSubjectId: top?.SubjectId, decision: decision, score: top?.Score,
            threshold: threshold, quality: quality, liveness: liveness, reasonCode: reasonCode, elapsed: time.GetElapsedTime(started));
        await db.SaveChangesAsync(ct);
        return new IdentificationResultContracts(decision, context.Modality, threshold, quality, liveness, candidates, gallerySize, reasonCode, reason);
    }
}
