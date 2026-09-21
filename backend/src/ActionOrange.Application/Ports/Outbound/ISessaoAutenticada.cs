using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

/// <summary>
/// Sessão do usuário no canal de entrega (cookie HttpOnly na API). Mantém os serviços de aplicação sem depender de HTTP.
/// </summary>
public interface ISessaoAutenticada
{
    /// <summary>Abre (ou reemite) a sessão do usuário com a organização do <paramref name="membroAtivo"/> selecionada.</summary>
    Task EntrarAsync(Usuario usuario, Parceiro? membroAtivo, CancellationToken cancellationToken = default);

    Task SairAsync(CancellationToken cancellationToken = default);
}
