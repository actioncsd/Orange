using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class TipoDeProjetoRepository(AppDbContext context) : ITipoDeProjetoRepository
{
    public async Task AddAsync(TipoDeProjeto tipo, CancellationToken cancellationToken = default)
        => await context.TiposDeProjeto.AddAsync(tipo, cancellationToken);

    public Task UpdateAsync(TipoDeProjeto tipo, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task RemoveAsync(TipoDeProjeto tipo, CancellationToken cancellationToken = default)
    {
        context.TiposDeProjeto.Remove(tipo);
        return Task.CompletedTask;
    }

    public async Task<TipoDeProjeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.TiposDeProjeto.Include(x => x.Gerentes).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TipoDeProjeto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default)
    {
        var query = context.TiposDeProjeto.Include(x => x.Gerentes).AsNoTracking().AsQueryable();

        if (ativo is not null)
            query = query.Where(x => x.Ativo == ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }

    public async Task<bool> ExisteComNomeAsync(string nome, Guid? ignorarId, CancellationToken cancellationToken = default)
    {
        var normalizado = nome.Trim().ToLower();
        return await context.TiposDeProjeto.AnyAsync(x => x.Nome.ToLower() == normalizado && x.Id != ignorarId, cancellationToken);
    }

    public async Task<bool> ExisteComSiglaAsync(string sigla, Guid? ignorarId, CancellationToken cancellationToken = default)
    {
        var normalizada = sigla.Trim().ToUpper();
        return await context.TiposDeProjeto.AnyAsync(x => x.Sigla == normalizada && x.Id != ignorarId, cancellationToken);
    }

    public async Task<bool> PossuiProjetosAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Projetos.AnyAsync(x => x.TipoDeProjetoId == id, cancellationToken);

    public async Task<IReadOnlySet<Guid>> ListarComProjetosAsync(CancellationToken cancellationToken = default)
        => (await context.Projetos.AsNoTracking().Select(x => x.TipoDeProjetoId).Distinct().ToListAsync(cancellationToken)).ToHashSet();
}
