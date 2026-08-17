using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class UsuarioRepository(AppDbContext context) : IUsuarioRepository
{
    public async Task AddAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        await context.Usuarios.AddAsync(usuario, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        context.Usuarios.Update(usuario);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Usuario?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Usuarios.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<Usuario?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        Email valorEmail;
        try
        {
            valorEmail = Email.Create(email);
        }
        catch (DomainException)
        {
            return null;
        }

        return await context.Usuarios.FirstOrDefaultAsync(x => x.Email == valorEmail, cancellationToken);
    }

    public async Task<IReadOnlyList<Usuario>> SearchAsync(Guid organizacaoId, string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        var query = context.Usuarios.AsNoTracking().Where(x => x.OrganizacaoId == organizacaoId);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLower();
            query = query.Where(x => x.Nome.ToLower().Contains(termo));
        }

        if (ativo is not null)
            query = query.Where(x => x.Ativo == ativo);

        return await query.OrderBy(x => x.Nome).ToListAsync(cancellationToken);
    }

    public async Task<bool> ExisteAlgumUsuarioAsync(Guid organizacaoId, CancellationToken cancellationToken = default)
        => await context.Usuarios.AnyAsync(x => x.OrganizacaoId == organizacaoId, cancellationToken);
}
