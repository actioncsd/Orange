using ActionOrange.Domain.Entities;

namespace ActionOrange.Application.Ports.Outbound;

public interface ITipoGerenteRepository
{
    Task AddAsync(TipoGerente tipo, CancellationToken cancellationToken = default);
    Task UpdateAsync(TipoGerente tipo, CancellationToken cancellationToken = default);
    Task RemoveAsync(TipoGerente tipo, CancellationToken cancellationToken = default);
    Task<TipoGerente?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TipoGerente>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default);
    Task<bool> ExisteComNomeAsync(string nome, Guid? ignorarId, CancellationToken cancellationToken = default);
    Task<bool> EmUsoAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ITipoDeProjetoRepository
{
    Task AddAsync(TipoDeProjeto tipo, CancellationToken cancellationToken = default);
    Task UpdateAsync(TipoDeProjeto tipo, CancellationToken cancellationToken = default);
    Task RemoveAsync(TipoDeProjeto tipo, CancellationToken cancellationToken = default);
    Task<TipoDeProjeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TipoDeProjeto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default);
    Task<bool> ExisteComNomeAsync(string nome, Guid? ignorarId, CancellationToken cancellationToken = default);
    Task<bool> ExisteComSiglaAsync(string sigla, Guid? ignorarId, CancellationToken cancellationToken = default);
    Task<bool> PossuiProjetosAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlySet<Guid>> ListarComProjetosAsync(CancellationToken cancellationToken = default);
}

public interface IProjetoGerenteRepository
{
    Task AddAsync(ProjetoGerente gerente, CancellationToken cancellationToken = default);
    Task RemoveAsync(ProjetoGerente gerente, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjetoGerente>> ListarDoProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default);
    Task<bool> ParceiroEhGerenteAsync(Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> ListarProjetosDoGerenteAsync(Guid parceiroId, CancellationToken cancellationToken = default);
}

public record MetadadosDoArquivo(Guid ProjetoId, string Nome, string ContentType, long Tamanho);

public interface IArquivoPropostaRepository
{
    Task AddAsync(ArquivoProposta arquivo, CancellationToken cancellationToken = default);
    Task UpdateAsync(ArquivoProposta arquivo, CancellationToken cancellationToken = default);
    Task RemoveAsync(ArquivoProposta arquivo, CancellationToken cancellationToken = default);
    Task<ArquivoProposta?> GetDoProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MetadadosDoArquivo>> ListarMetadadosAsync(IReadOnlyCollection<Guid> projetoIds, CancellationToken cancellationToken = default);
}
