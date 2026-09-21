using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ContaRepository(AppDbContext context) : IContaRepository
{
    public async Task AddAsync(Conta conta, CancellationToken cancellationToken = default)
        => await context.Contas.AddAsync(conta, cancellationToken);

    public Task UpdateAsync(Conta conta, CancellationToken cancellationToken = default)
    {
        context.Contas.Update(conta);
        return Task.CompletedTask;
    }

    public async Task<Conta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Contas.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<bool> ExisteComCnpjAsync(string cnpj, CancellationToken cancellationToken = default)
    {
        var valorCnpj = Cnpj.Create(cnpj);
        return await context.Contas.AnyAsync(x => x.Cnpj == valorCnpj, cancellationToken);
    }

    public async Task<IReadOnlyList<Conta>> SearchAsync(FiltroConta filtro, CancellationToken cancellationToken = default)
    {
        var query = context.Contas.AsNoTracking().AsQueryable();

        if (filtro.OrganizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == filtro.OrganizacaoId);

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var termo = filtro.Busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo) || x.RazaoSocial.ToLower().Contains(termo));
        }

        if (filtro.Ativo is not null)
            query = query.Where(x => x.Ativo == filtro.Ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }
}
