using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class OrganizacaoRepository(AppDbContext context) : IOrganizacaoRepository
{
    public async Task AddAsync(Organizacao organizacao, CancellationToken cancellationToken = default)
        => await context.Organizacoes.AddAsync(organizacao, cancellationToken);

    public async Task<Organizacao?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Organizacoes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<bool> ExisteComCnpjAsync(string cnpj, CancellationToken cancellationToken = default)
    {
        var valorCnpj = Cnpj.Create(cnpj);
        return await context.Organizacoes.AnyAsync(x => x.Cnpj == valorCnpj, cancellationToken);
    }

    public Task UpdateAsync(Organizacao organizacao, CancellationToken cancellationToken = default)
    {
        context.Organizacoes.Update(organizacao);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Organizacao>> GetAllAsync(CancellationToken cancellationToken = default)
        => await context.Organizacoes.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Organizacao>> ListarPorIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        => await context.Organizacoes.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken);
}
