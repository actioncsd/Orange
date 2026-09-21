using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class PlanejamentoProjetoRepository(AppDbContext context) : IPlanejamentoProjetoRepository
{
    public async Task AddAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default)
        => await context.PlanejamentosProjeto.AddAsync(planejamento, cancellationToken);

    public Task UpdateAsync(PlanejamentoProjeto planejamento, CancellationToken cancellationToken = default)
    {
        context.PlanejamentosProjeto.Update(planejamento);
        return Task.CompletedTask;
    }

    public async Task<PlanejamentoProjeto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.PlanejamentosProjeto.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<PlanejamentoProjeto?> GetDoParceiroNoProjetoAsync(
        Guid organizacaoId, Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default)
        => await context.PlanejamentosProjeto.IgnoreQueryFilters()
            .Where(x => x.OrganizacaoId == organizacaoId && x.ProjetoId == projetoId && x.ParceiroId == parceiroId)
            .OrderByDescending(x => x.Ativo)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> ExisteDoParceiroNoProjetoAsync(Guid projetoId, Guid parceiroId, CancellationToken cancellationToken = default)
        => await context.PlanejamentosProjeto.AnyAsync(x => x.ProjetoId == projetoId && x.ParceiroId == parceiroId, cancellationToken);

    // Consultas com o filtro de tenant: alocações, membros e apontamentos de outra organização nunca entram.
    public async Task<IReadOnlyList<AlocacaoDaEquipe>> ListarEquipeAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        var linhas = await (
            from alocacao in context.PlanejamentosProjeto.AsNoTracking()
            join membro in context.Parceiros.AsNoTracking() on alocacao.ParceiroId equals membro.Id
            join usuario in context.Usuarios.AsNoTracking() on membro.UsuarioId equals (Guid?)usuario.Id into identidades
            from usuario in identidades.DefaultIfEmpty()
            where alocacao.ProjetoId == projetoId
            select new { alocacao, membro, usuario })
            .ToListAsync(cancellationToken);

        if (linhas.Count == 0)
            return [];

        var horasApontadas = await context.ApontamentosProjeto.AsNoTracking()
            .Where(a => a.ProjetoId == projetoId)
            .GroupBy(a => a.ParceiroId)
            .Select(g => new { ParceiroId = g.Key, Horas = g.Sum(a => a.HorasAlocadas) })
            .ToDictionaryAsync(h => h.ParceiroId, h => h.Horas, cancellationToken);

        return linhas
            .Select(x => new AlocacaoDaEquipe(
                x.alocacao.Id, x.alocacao.ProjetoId, x.membro.Id, x.usuario?.Nome ?? x.membro.Nome, x.usuario?.Email.Value,
                x.membro.Funcao, x.membro.Perfil, x.membro.UsuarioId is not null, x.membro.Ativo, x.membro.CustoHora,
                x.alocacao.QuantidadeHorasParceiro, x.alocacao.CustoHoraParceiro, x.alocacao.CustoParceiroProjeto, x.alocacao.Ativo,
                horasApontadas.GetValueOrDefault(x.membro.Id)))
            .OrderByDescending(a => a.Ativo)
            .ThenBy(a => a.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
