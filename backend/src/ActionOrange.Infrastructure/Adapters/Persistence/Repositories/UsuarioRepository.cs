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
        => await context.Usuarios.AddAsync(usuario, cancellationToken);

    public Task UpdateAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        context.Usuarios.Update(usuario);
        return Task.CompletedTask;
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

    public async Task<bool> ExisteComCpfAsync(string cpf, CancellationToken cancellationToken = default)
    {
        var valorCpf = Cpf.Create(cpf);
        return await context.Usuarios.AnyAsync(x => x.Cpf == valorCpf, cancellationToken);
    }

    public async Task<IReadOnlyList<UsuarioMembro>> SearchMembrosAsync(FiltroUsuario filtro, CancellationToken cancellationToken = default)
    {
        var query =
            from membro in context.Parceiros.AsNoTracking()
            join usuario in context.Usuarios.AsNoTracking() on membro.UsuarioId equals (Guid?)usuario.Id
            where membro.OrganizacaoId == filtro.OrganizacaoId
            select new { usuario, membro };

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var termo = filtro.Busca.Trim().ToLower();
            query = query.Where(x => x.usuario.Nome.ToLower().Contains(termo));
        }

        if (filtro.Ativo is not null)
            query = query.Where(x => x.membro.Ativo == filtro.Ativo);

        var resultado = await query.OrderBy(x => x.usuario.Nome).ToListAsync(cancellationToken);
        return resultado.Select(x => new UsuarioMembro(x.usuario, x.membro)).ToList();
    }
}
