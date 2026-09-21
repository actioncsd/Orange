using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Queries;

namespace ActionOrange.Application.Ports.Inbound;

/// <summary>Equipe da organização ativa: quem é membro, com quais condições, e se o acesso está ativo.</summary>
public interface IEquipeService
{
    Task<IReadOnlyList<MembroEquipeDto>> ListarAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default);

    Task<MembroEquipeDto> AtualizarAsync(Guid id, AtualizarMembroCommand comando, CancellationToken cancellationToken = default);

    Task<MembroEquipeDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MembroEquipeDto> InativarAsync(Guid id, CancellationToken cancellationToken = default);
}
