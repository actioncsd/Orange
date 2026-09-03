using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class ConviteParceiroRepository(AppDbContext context) : IConviteParceiroRepository
{
    public async Task AddAsync(ConviteParceiro convite, CancellationToken cancellationToken = default)
    {
        await context.ConvitesParceiro.AddAsync(convite, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(ConviteParceiro convite, CancellationToken cancellationToken = default)
    {
        context.ConvitesParceiro.Update(convite);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ConviteParceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.ConvitesParceiro.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<ConviteParceiro?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
        => await context.ConvitesParceiro.FirstOrDefaultAsync(x => x.Token == token, cancellationToken);

    public async Task<bool> ExisteConvitePendenteAsync(Guid projetoId, string email, CancellationToken cancellationToken = default)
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

        return await context.ConvitesParceiro.AnyAsync(
            x => x.ProjetoId == projetoId && x.Email == valorEmail && x.Status == StatusConvite.Pendente, cancellationToken);
    }

    public async Task<IReadOnlyList<ConviteParceiro>> SearchAsync(FiltroConvite filtro, CancellationToken cancellationToken = default)
    {
        var query = context.ConvitesParceiro.AsNoTracking().AsQueryable();

        if (filtro.OrganizacaoId is not null)
            query = query.Where(x => x.OrganizacaoId == filtro.OrganizacaoId);

        if (filtro.ProjetoId is not null)
            query = query.Where(x => x.ProjetoId == filtro.ProjetoId);

        return await query.OrderByDescending(x => x.DataEnvio).ToListAsync(cancellationToken);
    }
}
