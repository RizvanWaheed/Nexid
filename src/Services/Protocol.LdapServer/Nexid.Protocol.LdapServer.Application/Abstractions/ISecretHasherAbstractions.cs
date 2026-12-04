namespace Nexid.Protocol.LdapServer.Application.Abstractions;

public interface ISecretHasherAbstractions
{
    string Hash(string secret);
    bool Verify(string secret, string hash);
}
