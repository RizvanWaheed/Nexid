namespace Nexid.Bio.Domain;

/// <summary>Stable machine-readable reasons (problem <c>code</c> and <c>reasonCode</c> of results).</summary>
public static class ReasonCodesDomain
{
    public const string SubjectNotFound = "subject.not_found";
    public const string SubjectExists = "subject.already_exists";
    public const string SubjectInactive = "subject.inactive";
    public const string SubjectLockedOut = "subject.locked_out";
    public const string ModalityMismatch = "request.modality_mismatch";
    public const string TemplateNotFound = "template.not_found";
    public const string NotEnrolled = "verification.not_enrolled";
    public const string ReenrollmentRequired = "verification.reenrollment_required";
    public const string DuplicateIdentity = "enrollment.duplicate_identity";
    public const string ModalityUnavailable = "modality.unavailable";
    public const string LivenessUnavailable = "liveness.unavailable";
    public const string PositionInvalid = "capture.position_invalid";
    public const string FrameCountInvalid = "capture.frame_count_invalid";
    public const string SourceNotAllowed = "capture.source_not_allowed";
    public const string ImageInvalid = "capture.image_invalid";
    public const string ImageTooLarge = "capture.image_too_large";
    public const string QualityInsufficient = "capture.quality_insufficient";
    public const string LivenessFailed = "capture.liveness_failed";
    public const string ExtractionFailed = "capture.extraction_failed";
}
