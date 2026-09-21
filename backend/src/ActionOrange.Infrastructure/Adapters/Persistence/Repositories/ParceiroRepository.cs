using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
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

    public async Task<IReadOnlyList<MembroDaOrganizacao>> ListarMembrosAsync(FiltroParceiro filtro, CancellationToken cancellationToken = default)
    {
        var membros = context.Parceiros.AsQueryable();

        if (filtro.Ativo is not null)
            membros = membros.Where(x => x.Ativo == filtro.Ativo);

        var resultado = await ComIdentidadeAsync(membros, cancellationToken);

        // A equipe de uma organização é pequena: a busca por nome ou e-mail roda sobre a lista já filtrada pelo tenant.
        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var termo = filtro.Busca.Trim();
            resultado = resultado
                .Where(m => m.Nome.Contains(termo, StringComparison.CurrentCultureIgnoreCase)
                    || (m.Email?.Contains(termo, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return resultado;
    }

    public async Task<MembroDaOrganizacao?> GetMembroAsync(Guid id, CancellationToken cancellationToken = default)
        => (await ComIdentidadeAsync(context.Parceiros.Where(x => x.Id == id), cancellationToken)).FirstOrDefault();

    public async Task<int> ContarAdministradoresAtivosAsync(CancellationToken cancellationToken = default)
        => await context.Parceiros.CountAsync(
            x => x.Ativo && x.UsuarioId != null && x.Perfil == PerfilUsuario.Administrador, cancellationToken);

    public async Task<IReadOnlyList<MembroDaOrganizacao>> ListarDisponiveisParaProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        var membros = context.Parceiros
            .Where(x => x.Ativo && x.UsuarioId != null && x.Funcao != FuncaoParceiro.Administrativo)
            .Where(x => !context.PlanejamentosProjeto.Any(p => p.ProjetoId == projetoId && p.ParceiroId == x.Id));

        return await ComIdentidadeAsync(membros, cancellationToken);
    }

    /// <summary>
    /// Junta cada membro (já filtrado pelo tenant) à sua identidade global. Nome e e-mail vêm do usuário quando há
    /// acesso; parceiros legados sem acesso usam o cadastro antigo.
    /// </summary>
    private async Task<List<MembroDaOrganizacao>> ComIdentidadeAsync(IQueryable<Parceiro> membros, CancellationToken cancellationToken)
    {
        var linhas = await (
            from membro in membros.AsNoTracking()
            join usuario in context.Usuarios.AsNoTracking() on membro.UsuarioId equals (Guid?)usuario.Id into identidades
            from usuario in identidades.DefaultIfEmpty()
            select new { membro, usuario })
            .ToListAsync(cancellationToken);

        return linhas
            .Select(x => new MembroDaOrganizacao(
                x.membro.Id, x.membro.UsuarioId, x.usuario?.Nome ?? x.membro.Nome, x.usuario?.Email.Value,
                x.membro.Cpf?.Value ?? x.usuario?.Cpf?.Value, x.membro.Perfil, x.membro.Funcao, x.membro.TipoContrato,
                x.membro.CustoHora, x.membro.Ativo, x.membro.DataEntrada))
            .OrderBy(m => m.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
