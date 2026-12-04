using Microsoft.Extensions.Logging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Messaging;
using Nexid.Directory.Application.Services;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.EventHandlers;

public sealed class UserErasureRequestedHandlerEventHandlers(UserService users, ILogger<UserErasureRequestedHandlerEventHandlers> logger) : EventHandlerMessaging<UserErasureRequestedEvents>
{
    protected override async Task HandleAsync(UserErasureRequestedEvents e, CancellationToken ct)
    {
        try
        {
            await users.EraseAsync(e.UserId, e.RequestId, ct);
        }
        catch (ConflictExceptionDomain ex)
        {
            // A business refusal must not block the event stream; the DSAR stays open for the DPO to resolve.
            logger.LogWarning("Erasure of {UserId} (request {RequestId}) refused: {Reason}", e.UserId, e.RequestId, ex.Message);
        }
    }
}
