using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Enums;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Repositories;

public class VinculoRepository(AppDbContext context) : IVinculoRepository
{
    public async Task<DadosDaMatriz> ObterMatrizAsync(FiltroDaMatriz filtro, CancellationToken cancellationToken = default)
    {
        var projetosQuery = context.Projetos.AsNoTracking().Where(p => p.Ativo);

        if (filtro.ProjetosPermitidos is not null)
        {
            var permitidos = filtro.ProjetosPermitidos.ToList();
            projetosQuery = projetosQuery.Where(p => permitidos.Contains(p.Id));
        }

        if (filtro.ProjetoId is not null)
            projetosQuery = projetosQuery.Where(p => p.Id == filtro.ProjetoId);

        if (filtro.TipoDeProjetoId is not null)
            projetosQuery = projetosQuery.Where(p => p.TipoDeProjetoId == filtro.TipoDeProjetoId);

        var projetos = await (
            from p in projetosQuery
            join t in context.TiposDeProjeto.AsNoTracking() on p.TipoDeProjetoId equals t.Id
            orderby p.Nome
            select new ProjetoDaMatriz(p.Id, p.CodigoProjeto, p.Nome, t.Id, t.Nome, t.ControlaCustoEVenda))
            .ToListAsync(cancellationToken);

        var colaboradoresQuery =
            from m in context.Parceiros.AsNoTracking()
            join u in context.Usuarios.AsNoTracking() on m.UsuarioId equals (Guid?)u.Id
            where m.Ativo && m.Funcao != FuncaoParceiro.Administrativo
            select new { m.Id, u.Nome, m.Funcao, m.CustoHora };

        if (filtro.ParceiroId is not null)
            colaboradoresQuery = colaboradoresQuery.Where(c => c.Id == filtro.ParceiroId);

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
        {
            var termo = filtro.Busca.Trim().ToLower();
            colaboradoresQuery = colaboradoresQuery.Where(c => c.Nome.ToLower().Contains(termo));
        }

        var colaboradores = (await colaboradoresQuery.OrderBy(c => c.Nome).ToListAsync(cancellationToken))
            .Select(c => new ColaboradorDaMatriz(c.Id, c.Nome, c.Funcao.ToString(), c.CustoHora))
            .ToList();

        var idsProjetos = projetos.Select(p => p.Id).ToList();
        var idsColaboradores = colaboradores.Select(c => c.Id).ToList();

        var planejamentos = await context.PlanejamentosProjeto.AsNoTracking()
            .Where(v => idsProjetos.Contains(v.ProjetoId) && idsColaboradores.Contains(v.ParceiroId))
            .ToListAsync(cancellationToken);

        if (filtro.Ativo is not null)
            planejamentos = planejamentos.Where(v => v.Ativo == filtro.Ativo).ToList();

        var realizadas = await HorasRealizadasAsync(idsProjetos, idsColaboradores, cancellationToken);
        var custoHoraDoMembro = colaboradores.ToDictionary(c => c.Id, c => c.CustoHora);

        var vinculos = planejamentos
            .Select(v => new VinculoDaMatriz(
                v.Id, v.ProjetoId, v.ParceiroId, v.QuantidadeHorasParceiro, v.CustoHoraParceiro, custoHoraDoMembro[v.ParceiroId],
                v.CustoParceiroProjeto, v.Ativo, realizadas.GetValueOrDefault((v.ProjetoId, v.ParceiroId))))
            .ToList();

        return new DadosDaMatriz(projetos, colaboradores, vinculos);
    }

    public async Task<VinculoDaMatriz?> ObterVinculoAsync(Guid vinculoId, CancellationToken cancellationToken = default)
    {
        var linha = await (
            from v in context.PlanejamentosProjeto.AsNoTracking()
            join m in context.Parceiros.AsNoTracking() on v.ParceiroId equals m.Id
            where v.Id == vinculoId
            select new { Vinculo = v, m.CustoHora })
            .FirstOrDefaultAsync(cancellationToken);

        if (linha is null)
            return null;

        var vinculo = linha.Vinculo;
        var realizadas = await HorasRealizadasAsync([vinculo.ProjetoId], [vinculo.ParceiroId], cancellationToken);

        return new VinculoDaMatriz(
            vinculo.Id, vinculo.ProjetoId, vinculo.ParceiroId, vinculo.QuantidadeHorasParceiro, vinculo.CustoHoraParceiro, linha.CustoHora,
            vinculo.CustoParceiroProjeto, vinculo.Ativo, realizadas.GetValueOrDefault((vinculo.ProjetoId, vinculo.ParceiroId)));
    }

    private async Task<Dictionary<(Guid ProjetoId, Guid ParceiroId), decimal>> HorasRealizadasAsync(
        IReadOnlyCollection<Guid> projetoIds, IReadOnlyCollection<Guid> parceiroIds, CancellationToken cancellationToken)
    {
        var linhas = await context.ApontamentosProjeto.AsNoTracking()
            .Where(a => projetoIds.Contains(a.ProjetoId) && parceiroIds.Contains(a.ParceiroId))
            .GroupBy(a => new { a.ProjetoId, a.ParceiroId })
            .Select(g => new { g.Key.ProjetoId, g.Key.ParceiroId, Horas = g.Sum(a => a.HorasAlocadas) })
            .ToListAsync(cancellationToken);

        return linhas.ToDictionary(l => (l.ProjetoId, l.ParceiroId), l => l.Horas);
    }
}
