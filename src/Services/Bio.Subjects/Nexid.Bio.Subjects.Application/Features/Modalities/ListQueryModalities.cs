using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Modalities;

/// <summary>
/// Capabilities of every modality (fan-out), for clients that pick a modality at run time. A modality whose service is
/// not deployed or does not answer is listed with <c>available: false</c>.
/// </summary>
public sealed record ListQueryModalities : IQueryCqrs<IReadOnlyList<object>>;
