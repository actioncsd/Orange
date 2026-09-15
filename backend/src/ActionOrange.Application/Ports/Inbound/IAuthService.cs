using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IAuthService
{
    Task<SessaoDto> LoginAsync(LoginCommand comando, CancellationToken cancellationToken = default);

    /// <summary>Cria a organização com o primeiro administrador e já abre a sessão dele nela.</summary>
    Task<CadastroOrganizacaoResultDto> CadastrarOrganizacaoAsync(CadastrarOrganizacaoCommand comando, CancellationToken cancellationToken = default);

    Task<SessaoDto> ObterSessaoAtualAsync(CancellationToken cancellationToken = default);

    Task<SessaoDto> TrocarOrganizacaoAsync(TrocarOrganizacaoCommand comando, CancellationToken cancellationToken = default);

    Task SairAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Confere se a sessão continua válida: usuário ativo, security stamp igual e, com organização selecionada,
    /// vínculo ativo com o mesmo perfil numa organização não suspensa.
    /// </summary>
    Task<bool> ValidarSessaoAsync(ValidarSessaoQuery query, CancellationToken cancellationToken = default);
}
