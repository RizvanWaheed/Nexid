using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests</c>: Record a privacy request.</summary>
public sealed record CreateCommandPrivacyRequests(RegisterDsarInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
