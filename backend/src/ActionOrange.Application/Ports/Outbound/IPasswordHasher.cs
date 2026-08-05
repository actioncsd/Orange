namespace ActionOrange.Application.Ports.Outbound;

public interface IPasswordHasher
{
    string Hash(string senhaPura);
    bool Verify(string senhaPura, string hash);
}
