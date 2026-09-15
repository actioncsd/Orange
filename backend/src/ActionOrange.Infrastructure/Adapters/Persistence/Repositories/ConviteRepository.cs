using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ConviteRepository(AppDbContext context) : IConviteRepository
{
    public async Task AddAsync(Convite convite, CancellationToken cancellationToken = default)
        => await context.Convites.AddAsync(convite, cancellationToken);

    public Task UpdateAsync(Convite convite, CancellationToken cancellationToken = default)
    {
        context.Convites.Update(convite);
        return Task.CompletedTask;
    }

    public async Task<Convite?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Convites.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    // Ignora o filtro de tenant: o convite é localizado pelo token em requisições anônimas.
    public async Task<Convite?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var hash = Convite.CalcularHashDoToken(token);
        return await context.Convites.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
    }

    public async Task<bool> ExistePendenteAsync(string email, Guid? projetoId, CancellationToken cancellationToken = default)
    {
        Email valorEmail;
        try
        {
            valorEmail = Email.Create(email);
        }
        catch (DomainException)
        {
            return false;
        }

        return await context.Convites.AnyAsync(
            x => x.Email == valorEmail && x.ProjetoId == projetoId && x.Status == StatusConvite.Pendente, cancellationToken);
    }

    public async Task<IReadOnlyList<Convite>> SearchAsync(FiltroConvite filtro, CancellationToken cancellationToken = default)
    {
        var query = context.Convites.AsNoTracking().AsQueryable();

        if (filtro.ProjetoId is not null)
            query = query.Where(x => x.ProjetoId == filtro.ProjetoId);

        if (filtro.ProjetoIds is not null)
            query = query.Where(x => x.ProjetoId != null && filtro.ProjetoIds.Contains(x.ProjetoId.Value));

        if (filtro.Status is not null)
            query = query.Where(x => x.Status == filtro.Status);

        return await query.OrderByDescending(x => x.DataEnvio).ToListAsync(cancellationToken);
    }
}
