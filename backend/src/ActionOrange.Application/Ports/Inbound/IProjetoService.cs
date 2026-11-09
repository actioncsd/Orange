using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

public interface IProjetoService
{
    Task<ProjetoDto> CreateAsync(CriarProjetoCommand comando, CancellationToken cancellationToken = default);

    Task<ProjetoDto> UpdateAsync(Guid id, AtualizarProjetoCommand comando, CancellationToken cancellationToken = default);

    Task<ProjetoDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProjetoDto> InativarAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Administrador vê todos os projetos da organização; Gestor, somente os que gerencia.</summary>
    Task<IReadOnlyList<ProjetoDto>> SearchAsync(BuscarProjetosQuery query, CancellationToken cancellationToken = default);

    Task<ProjetoDetalheDto> ObterAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ArquivoPropostaDto> EnviarPropostaAsync(Guid projetoId, string nomeArquivo, byte[] conteudo, CancellationToken cancellationToken = default);

    Task<ArquivoPropostaConteudoDto> ObterPropostaAsync(Guid projetoId, CancellationToken cancellationToken = default);

    Task RemoverPropostaAsync(Guid projetoId, CancellationToken cancellationToken = default);

    // Equipe do projeto: Administrador da organização ou o gerente responsável pelo projeto.
    Task<IReadOnlyList<AlocacaoEquipeDto>> ListarEquipeAsync(Guid projetoId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MembroDisponivelDto>> ListarDisponiveisParaEquipeAsync(Guid projetoId, CancellationToken cancellationToken = default);

    Task<AlocacaoEquipeDto> AdicionarNaEquipeAsync(Guid projetoId, AdicionarNaEquipeCommand comando, CancellationToken cancellationToken = default);

    Task<AlocacaoEquipeDto> AtualizarAlocacaoAsync(
        Guid projetoId, Guid alocacaoId, AtualizarAlocacaoCommand comando, CancellationToken cancellationToken = default);

    Task<AlocacaoEquipeDto> AtivarAlocacaoAsync(Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken = default);

    Task<AlocacaoEquipeDto> InativarAlocacaoAsync(Guid projetoId, Guid alocacaoId, CancellationToken cancellationToken = default);
}
