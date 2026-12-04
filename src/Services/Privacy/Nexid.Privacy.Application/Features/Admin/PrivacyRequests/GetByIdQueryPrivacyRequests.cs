using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>GET <c>/api/admin/privacy/requests/{id:guid}</c>: Get privacy request.</summary>
public sealed record GetByIdQueryPrivacyRequests(Guid Id) : IQueryCqrs<DsarDetailViewContracts>;
