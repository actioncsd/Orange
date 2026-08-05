using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ContaRepository(AppDbContext context) : IContaRepository
{
    public async Task AddAsync(Conta conta, CancellationToken cancellationToken = default)
    {
        await context.Contas.AddAsync(conta, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Conta conta, CancellationToken cancellationToken = default)
    {
        context.Contas.Update(conta);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Conta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Contas.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Conta>> SearchAsync(Guid? organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        var query = context.Contas.AsNoTracking().AsQueryable();

        if (organizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == organizacaoId);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo) || x.RazaoSocial.ToLower().Contains(termo));
        }

        if (ativo is not null)
            query = query.Where(x => x.Ativo == ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }
}
