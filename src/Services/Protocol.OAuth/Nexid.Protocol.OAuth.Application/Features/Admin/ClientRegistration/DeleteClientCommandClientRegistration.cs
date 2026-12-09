using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>DELETE <c>/api/admin/oauth/registration/clients/{applicationId:guid}</c>: Delete a self-registered client.</summary>
public sealed record DeleteClientCommandClientRegistration(Guid ApplicationId) : ICommandCqrs<OutcomeCqrs>;
