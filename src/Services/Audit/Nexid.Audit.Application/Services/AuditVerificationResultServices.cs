namespace Nexid.Audit.Application.Services;

public sealed record AuditVerificationResultServices(bool Valid, long EventsChecked, long? FirstInvalidSequence, string? Reason);
