using System.Text;
using Nexid.Common.Cqrs;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests/{id:guid}/start</c>: Start processing a privacy request.</summary>
public sealed record StartCommandPrivacyRequests(Guid Id) : ICommandCqrs<OutcomeCqrs>;
