using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests/{id:guid}/fulfil-access</c>: Add fulfil access to request.</summary>
public sealed record FulfilAccessCommandPrivacyRequests(Guid Id) : ICommandCqrs<DsarStatusResponseContracts>;
