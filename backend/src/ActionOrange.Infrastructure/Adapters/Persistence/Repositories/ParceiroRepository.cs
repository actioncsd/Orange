using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ParceiroRepository(AppDbContext context) : IParceiroRepository
{
    public async Task AddAsync(Parceiro parceiro, CancellationToken cancellationToken = default)
        => await context.Parceiros.AddAsync(parceiro, cancellationToken);

    public Task UpdateAsync(Parceiro parceiro, CancellationToken cancellationToken = default)
    {
        context.Parceiros.Update(parceiro);
        return Task.CompletedTask;
    }

    public async Task<Parceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Parceiros.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    // Ignora o filtro de tenant porque o CPF é único em todo o banco (índice global); retorna só um booleano.
    public async Task<bool> ExisteComCpfAsync(string cpf, CancellationToken cancellationToken = default)
    {
        var valorCpf = Cpf.Create(cpf);
        return await context.Parceiros.IgnoreQueryFilters().AnyAsync(x => x.Cpf == valorCpf, cancellationToken);
    }

    public async Task<IReadOnlyList<Parceiro>> SearchAsync(FiltroParceiro filtro, CancellationToken cancellationToken = default)
    {
        var query = context.Parceiros.AsNoTracking().AsQueryable();

        if (filtro.OrganizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == filtro.OrganizacaoId);

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var termo = filtro.Busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo));
        }

        if (filtro.Ativo is not null)
            query = query.Where(x => x.Ativo == filtro.Ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }
}
