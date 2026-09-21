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
}
