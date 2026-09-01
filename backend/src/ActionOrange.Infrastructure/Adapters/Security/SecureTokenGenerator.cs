using System.Security.Cryptography;
using ActionOrange.Application.Ports.Outbound;

namespace ActionOrange.Infrastructure.Adapters.Security;

public class SecureTokenGenerator : ISecureTokenGenerator
{
    public string Gerar() => RandomNumberGenerator.GetHexString(64, lowercase: true);
}
