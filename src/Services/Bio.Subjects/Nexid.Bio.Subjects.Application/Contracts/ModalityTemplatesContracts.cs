using System.Text.Json;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Contracts;

/// <summary>One modality's templates of a subject, for the admin console (metadata only).</summary>
[WireName("ModalityTemplates")]
public sealed record ModalityTemplatesContracts(string Modality, string Service, bool Available, JsonElement? Templates);
