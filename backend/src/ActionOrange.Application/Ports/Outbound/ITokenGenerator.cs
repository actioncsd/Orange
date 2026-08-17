using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record TokenGerado(string Token, DateTime ExpiraEm);

public interface ITokenGenerator
{
    TokenGerado Generate(Usuario usuario);
}
