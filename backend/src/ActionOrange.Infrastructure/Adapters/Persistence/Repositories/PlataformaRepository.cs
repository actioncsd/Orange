using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

/// <summary>
/// Único repositório que agrega todos os tenants (IgnoreQueryFilters). Uso restrito ao backoffice da plataforma, que só
/// recebe dados de cadastro e contagens.
/// </summary>
public class PlataformaRepository(AppDbContext context) : IPlataformaRepository
{
    private const int TamanhoCnpj = 14;

    public async Task<IReadOnlyList<ResumoOrganizacaoPlataforma>> ListarOrganizacoesAsync(
        FiltroOrganizacoesPlataforma filtro, CancellationToken cancellationToken = default)
    {
        var organizacoes = context.Organizacoes.AsNoTracking();

        if (filtro.Ativo is not null)
            organizacoes = organizacoes.Where(o => o.Ativo == filtro.Ativo);

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var digitos = new string(filtro.Busca.Where(char.IsDigit).ToArray());

            if (digitos.Length == TamanhoCnpj && TentarCnpj(digitos) is { } cnpj)
            {
                organizacoes = organizacoes.Where(o => o.Cnpj == cnpj);
            }
            else
            {
                var termo = filtro.Busca.Trim().ToLower();
                organizacoes = organizacoes.Where(o => o.Nome.ToLower().Contains(termo) || o.RazaoSocial.ToLower().Contains(termo));
            }
        }

        return await ResumirAsync(organizacoes.OrderBy(o => o.Nome), cancellationToken);
    }

    public async Task<ResumoOrganizacaoPlataforma?> ObterOrganizacaoAsync(Guid organizacaoId, CancellationToken cancellationToken = default)
        => (await ResumirAsync(context.Organizacoes.AsNoTracking().Where(o => o.Id == organizacaoId), cancellationToken)).FirstOrDefault();

    public async Task<IReadOnlyList<AdministradorDaOrganizacao>> ListarAdministradoresAsync(
        Guid organizacaoId, CancellationToken cancellationToken = default)
    {
        var administradores = await (
            from membro in context.Parceiros.IgnoreQueryFilters().AsNoTracking()
            join usuario in context.Usuarios.AsNoTracking() on membro.UsuarioId equals (Guid?)usuario.Id
            where membro.OrganizacaoId == organizacaoId && membro.Perfil == PerfilUsuario.Administrador
            select new { usuario, membro.Ativo })
            .ToListAsync(cancellationToken);

        return administradores
            .Select(a => new AdministradorDaOrganizacao(a.usuario.Nome, a.usuario.Email.Value, a.Ativo && a.usuario.Ativo))
            .OrderByDescending(a => a.Ativo)
            .ThenBy(a => a.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private async Task<List<ResumoOrganizacaoPlataforma>> ResumirAsync(IQueryable<Organizacao> organizacoes, CancellationToken cancellationToken)
    {
        var lista = await organizacoes.ToListAsync(cancellationToken);
        if (lista.Count == 0)
            return [];

        var ids = lista.Select(o => o.Id).ToList();

        var membros = await context.Parceiros.IgnoreQueryFilters().AsNoTracking()
            .Where(p => ids.Contains(p.OrganizacaoId) && p.Ativo && p.UsuarioId != null)
            .GroupBy(p => p.OrganizacaoId)
            .Select(g => new
            {
                OrganizacaoId = g.Key,
                Membros = g.Count(),
                Administradores = g.Count(p => p.Perfil == PerfilUsuario.Administrador),
            })
            .ToDictionaryAsync(x => x.OrganizacaoId, cancellationToken);

        var projetosAtivos = await context.Projetos.IgnoreQueryFilters().AsNoTracking()
            .Where(p => ids.Contains(p.OrganizacaoId) && p.Ativo)
            .GroupBy(p => p.OrganizacaoId)
            .Select(g => new { OrganizacaoId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.OrganizacaoId, x => x.Total, cancellationToken);

        var ultimosApontamentos = await context.ApontamentosProjeto.IgnoreQueryFilters().AsNoTracking()
            .Where(a => ids.Contains(a.OrganizacaoId))
            .GroupBy(a => a.OrganizacaoId)
            .Select(g => new { OrganizacaoId = g.Key, Ultimo = g.Max(a => a.DataApontamento) })
            .ToDictionaryAsync(x => x.OrganizacaoId, x => x.Ultimo, cancellationToken);

        return lista
            .Select(o =>
            {
                var contagem = membros.GetValueOrDefault(o.Id);
                return new ResumoOrganizacaoPlataforma(
                    o.Id, o.Nome, o.RazaoSocial, o.Cnpj.Value, o.Email.Value, o.Telefone == null ? string.Empty : o.Telefone.Value, o.Cidade, o.Uf, o.Ativo,
                    contagem?.Membros ?? 0, contagem?.Administradores ?? 0, projetosAtivos.GetValueOrDefault(o.Id),
                    ultimosApontamentos.TryGetValue(o.Id, out var ultimo) ? ultimo : null);
            })
            .ToList();
    }

    private static Cnpj? TentarCnpj(string digitos)
    {
        try
        {
            return Cnpj.Create(digitos);
        }
        catch (Domain.Exceptions.DomainException)
        {
            return null;
        }
    }
}
