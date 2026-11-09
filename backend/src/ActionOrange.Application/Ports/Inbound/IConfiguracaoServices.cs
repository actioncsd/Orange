using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;

namespace ActionOrange.Application.Ports.Inbound;

public interface ITipoGerenteService
{
    Task<IReadOnlyList<TipoGerenteDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default);
    Task<TipoGerenteDto> CreateAsync(CriarTipoGerenteCommand comando, CancellationToken cancellationToken = default);
    Task<TipoGerenteDto> UpdateAsync(Guid id, AtualizarTipoGerenteCommand comando, CancellationToken cancellationToken = default);
    Task<TipoGerenteDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TipoGerenteDto> InativarAsync(Guid id, CancellationToken cancellationToken = default);
    Task ExcluirAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ITipoDeProjetoService
{
    Task<IReadOnlyList<TipoDeProjetoDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default);
    Task<TipoDeProjetoDto> ObterAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TipoDeProjetoDto> CreateAsync(CriarTipoDeProjetoCommand comando, CancellationToken cancellationToken = default);
    Task<TipoDeProjetoDto> UpdateAsync(Guid id, AtualizarTipoDeProjetoCommand comando, CancellationToken cancellationToken = default);
    Task<TipoDeProjetoDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TipoDeProjetoDto> InativarAsync(Guid id, CancellationToken cancellationToken = default);
    Task ExcluirAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProximoCodigoDto> ProximoCodigoAsync(Guid id, CancellationToken cancellationToken = default);
}
