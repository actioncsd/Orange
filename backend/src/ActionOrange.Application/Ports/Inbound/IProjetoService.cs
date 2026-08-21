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

    Task<IReadOnlyList<ProjetoDto>> SearchAsync(BuscarProjetosQuery query, CancellationToken cancellationToken = default);

    Task<PlanejamentoProjetoDto> CreatePlanejamentoAsync(Guid projetoId, CriarPlanejamentoCommand comando, CancellationToken cancellationToken = default);

    Task<PlanejamentoProjetoDto> UpdatePlanejamentoAsync(Guid planejamentoId, AtualizarPlanejamentoCommand comando, CancellationToken cancellationToken = default);

    Task<PlanejamentoProjetoDto> AtivarPlanejamentoAsync(Guid planejamentoId, CancellationToken cancellationToken = default);

    Task<PlanejamentoProjetoDto> InativarPlanejamentoAsync(Guid planejamentoId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlanejamentoProjetoDto>> ListPlanejamentosAsync(Guid projetoId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjetoDto>> ListVinculadosAoParceiroAsync(Guid parceiroId, CancellationToken cancellationToken = default);
}
