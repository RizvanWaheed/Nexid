using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Enrollments;

/// <summary>Enrolls a template for a registered subject. <paramref name="Actor"/> is "user:{id}", "client:{id}" or "service:{name}".</summary>
public sealed record CreateCommandEnrollments(Guid SubjectId, CaptureInputContracts Capture, string Actor) : ICommandCqrs<EnrollmentResultContracts>;
