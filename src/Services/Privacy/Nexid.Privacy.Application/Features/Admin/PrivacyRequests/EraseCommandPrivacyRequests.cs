using System.Text;
using Nexid.Common.Cqrs;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests/{id:guid}/erase</c>: Erase the subject's personal data.</summary>
public sealed record EraseCommandPrivacyRequests(Guid Id) : ICommandCqrs<OutcomeCqrs>;
