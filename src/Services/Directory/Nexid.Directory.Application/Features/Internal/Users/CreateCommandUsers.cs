using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>POST <c>/internal/users</c>: Create user.</summary>
public sealed record CreateCommandUsers(CreateUserRequestContracts Request) : ICommandCqrs<UserDtoContracts>;
