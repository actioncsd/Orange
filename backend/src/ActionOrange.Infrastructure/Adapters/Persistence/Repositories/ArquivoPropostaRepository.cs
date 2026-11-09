using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ArquivoPropostaRepository(AppDbContext context) : IArquivoPropostaRepository
{
    public async Task AddAsync(ArquivoProposta arquivo, CancellationToken cancellationToken = default)
        => await context.ArquivosProposta.AddAsync(arquivo, cancellationToken);

    public Task UpdateAsync(ArquivoProposta arquivo, CancellationToken cancellationToken = default)
    {
        context.ArquivosProposta.Update(arquivo);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(ArquivoProposta arquivo, CancellationToken cancellationToken = default)
    {
        context.ArquivosProposta.Remove(arquivo);
        return Task.CompletedTask;
    }

    public async Task<ArquivoProposta?> GetDoProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default)
        => await context.ArquivosProposta.FirstOrDefaultAsync(x => x.ProjetoId == projetoId, cancellationToken);

    public async Task<IReadOnlyList<MetadadosDoArquivo>> ListarMetadadosAsync(IReadOnlyCollection<Guid> projetoIds, CancellationToken cancellationToken = default)
        => await context.ArquivosProposta.AsNoTracking()
            .Where(x => projetoIds.Contains(x.ProjetoId))
            .Select(x => new MetadadosDoArquivo(x.ProjetoId, x.Nome, x.ContentType, x.Tamanho))
            .ToListAsync(cancellationToken);
}
