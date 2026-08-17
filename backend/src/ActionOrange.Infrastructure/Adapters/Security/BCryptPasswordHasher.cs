using ActionOrange.Application.Ports.Outbound;

namespace ActionOrange.Infrastructure.Adapters.Security;

public class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string senhaPura) => BCrypt.Net.BCrypt.HashPassword(senhaPura, workFactor: 12);

    public bool Verify(string senhaPura, string hash) => BCrypt.Net.BCrypt.Verify(senhaPura, hash);
}
