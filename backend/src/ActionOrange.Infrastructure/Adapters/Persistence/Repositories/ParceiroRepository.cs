using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ParceiroRepository(AppDbContext context) : IParceiroRepository
{
    public async Task AddAsync(Parceiro parceiro, CancellationToken cancellationToken = default)
    {
        await context.Parceiros.AddAsync(parceiro, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Parceiro parceiro, CancellationToken cancellationToken = default)
    {
        context.Parceiros.Update(parceiro);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Parceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Parceiros.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<Parceiro?> GetByIdEntreOrganizacoesAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Parceiros.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Parceiro>> SearchAsync(Guid? organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        var query = context.Parceiros.AsNoTracking().AsQueryable();

        if (organizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == organizacaoId);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo));
        }

        if (ativo is not null)
            query = query.Where(x => x.Ativo == ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }
}
