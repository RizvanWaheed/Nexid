using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>POST <c>/api/admin/privacy/purposes</c>: Add a processing purpose.</summary>
public sealed record CreateCommandConsentPurposes(ConsentPurposeInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
