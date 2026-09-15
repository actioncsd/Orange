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

    public async Task<Parceiro?> GetByUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default)
        => await context.Parceiros.FirstOrDefaultAsync(x => x.UsuarioId == usuarioId, cancellationToken);

    // Ignora o filtro de tenant: o login é anônimo e precisa conhecer as organizações do usuário.
    public async Task<IReadOnlyList<Parceiro>> ListarVinculosAtivosDoUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
        => await context.Parceiros.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && x.Ativo)
            .Where(x => context.Organizacoes.Any(o => o.Id == x.OrganizacaoId && o.Ativo))
            .OrderBy(x => x.DataEntrada)
            .ToListAsync(cancellationToken);

    // Ignora o filtro de tenant porque o aceite de convite é anônimo; a organização é informada explicitamente.
    public async Task<bool> ExisteComCpfAsync(Guid organizacaoId, string cpf, CancellationToken cancellationToken = default)
    {
        var valorCpf = Cpf.Create(cpf);
        return await context.Parceiros.IgnoreQueryFilters()
            .AnyAsync(x => x.OrganizacaoId == organizacaoId && x.Cpf == valorCpf, cancellationToken);
    }

    public async Task<Parceiro?> GetMembroDoUsuarioNaOrganizacaoAsync(Guid organizacaoId, Guid usuarioId, CancellationToken cancellationToken = default)
        => await context.Parceiros.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.OrganizacaoId == organizacaoId && x.UsuarioId == usuarioId, cancellationToken);

    public async Task<Parceiro?> GetByIdNaOrganizacaoAsync(Guid organizacaoId, Guid id, CancellationToken cancellationToken = default)
        => await context.Parceiros.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.OrganizacaoId == organizacaoId && x.Id == id, cancellationToken);

    public async Task<Parceiro?> GetByCpfNaOrganizacaoAsync(Guid organizacaoId, string cpf, CancellationToken cancellationToken = default)
    {
        var valorCpf = Cpf.Create(cpf);
        return await context.Parceiros.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.OrganizacaoId == organizacaoId && x.Cpf == valorCpf, cancellationToken);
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
