using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public record TokenGerado(string Token, DateTime ExpiraEm);

public interface ITokenGenerator
{
    /// <summary>Gera a sessão do usuário na organização do <paramref name="membroAtivo"/> (nulo: sem organização selecionada).</summary>
    TokenGerado Generate(Usuario usuario, Parceiro? membroAtivo);
}
