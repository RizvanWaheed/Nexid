using System.Security.Cryptography;
using System.Text;

namespace Nexid.Auth.Password.Application.Abstractions;

/// <summary>Port implemented by <c>HibpClientServices</c>.</summary>
public interface IHibpClientAbstractions
{
    Task<int?> GetBreachCountAsync(string password, CancellationToken ct = default);
}
