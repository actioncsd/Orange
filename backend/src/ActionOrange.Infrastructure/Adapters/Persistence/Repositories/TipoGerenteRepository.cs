using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class TipoGerenteRepository(AppDbContext context) : ITipoGerenteRepository
{
    public async Task AddAsync(TipoGerente tipo, CancellationToken cancellationToken = default)
        => await context.TiposGerente.AddAsync(tipo, cancellationToken);

    public Task UpdateAsync(TipoGerente tipo, CancellationToken cancellationToken = default)
    {
        context.TiposGerente.Update(tipo);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(TipoGerente tipo, CancellationToken cancellationToken = default)
    {
        context.TiposGerente.Remove(tipo);
        return Task.CompletedTask;
    }

    public async Task<TipoGerente?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.TiposGerente.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TipoGerente>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default)
    {
        var query = context.TiposGerente.AsNoTracking().AsQueryable();

        if (ativo is not null)
            query = query.Where(x => x.Ativo == ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }

    public async Task<bool> ExisteComNomeAsync(string nome, Guid? ignorarId, CancellationToken cancellationToken = default)
    {
        var normalizado = nome.Trim().ToLower();
        return await context.TiposGerente.AnyAsync(x => x.Nome.ToLower() == normalizado && x.Id != ignorarId, cancellationToken);
    }

    public async Task<bool> EmUsoAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.ProjetosGerentes.AnyAsync(x => x.TipoGerenteId == id, cancellationToken)
            || await context.Set<TipoDeProjetoGerente>().AnyAsync(x => x.TipoGerenteId == id, cancellationToken);
}
