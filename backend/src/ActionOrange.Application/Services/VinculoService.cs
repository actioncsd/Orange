using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

public class VinculoService(
    IVinculoRepository vinculoRepository,
    IProjetoRepository projetoRepository,
    IProjetoGerenteRepository projetoGerenteRepository,
    ITipoDeProjetoRepository tipoDeProjetoRepository,
    IParceiroRepository parceiroRepository,
    IPlanejamentoProjetoRepository planejamentoRepository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext) : IVinculoService
{
    private const int TamanhoMaximoDaPagina = 200;

    public async Task<VinculosMatrizDto> ObterMatrizAsync(BuscarVinculosQuery query, CancellationToken cancellationToken = default)
    {
        var permitidos = await ProjetosPermitidosAsync(cancellationToken);
        var filtro = new FiltroDaMatriz(permitidos, query.ProjetoId, query.ParceiroId, query.TipoDeProjetoId, query.Ativo, query.Busca);
        var dados = await vinculoRepository.ObterMatrizAsync(filtro, cancellationToken);

        var pagina = Math.Max(query.Pagina, 1);
        var tamanho = Math.Clamp(query.Tamanho, 1, TamanhoMaximoDaPagina);

        var projetos = dados.Projetos;
        var colaboradores = dados.Colaboradores;
        int total;

        if (query.Visao == VisaoDosVinculos.PorProjeto)
        {
            total = projetos.Count;
            projetos = projetos.Skip((pagina - 1) * tamanho).Take(tamanho).ToList();
        }
        else
        {
            total = colaboradores.Count;
            colaboradores = colaboradores.Skip((pagina - 1) * tamanho).Take(tamanho).ToList();
        }

        var idsProjetos = projetos.Select(p => p.Id).ToHashSet();
        var idsColaboradores = colaboradores.Select(c => c.Id).ToHashSet();
        var vinculos = dados.Vinculos.Where(v => idsProjetos.Contains(v.ProjetoId) && idsColaboradores.Contains(v.ParceiroId)).ToList();
        var controla = projetos.ToDictionary(p => p.Id, p => p.ControlaCustoEVenda);
        var veCusto = PodeVerCusto;

        var vinculosDto = vinculos.Select(v => MontarDto(v, controla[v.ProjetoId], veCusto)).ToList();

        var projetosDto = projetos.Select(p =>
        {
            var doProjeto = vinculos.Where(v => v.ProjetoId == p.Id).ToList();
            var planejadas = doProjeto.Sum(v => v.HorasPlanejadas);
            var realizadas = doProjeto.Sum(v => v.HorasRealizadas);
            decimal? custo = veCusto && p.ControlaCustoEVenda ? doProjeto.Sum(v => v.CustoPlanejado) : null;

            return new ProjetoDoVinculoDto(
                p.Id, p.CodigoProjeto, p.Nome, p.TipoDeProjetoId, p.TipoProjeto, p.ControlaCustoEVenda, planejadas, realizadas,
                planejadas - realizadas, custo);
        }).ToList();

        var colaboradoresDto = colaboradores.Select(c =>
        {
            var doColaborador = vinculos.Where(v => v.ParceiroId == c.Id).ToList();
            var planejadas = doColaborador.Sum(v => v.HorasPlanejadas);
            var realizadas = doColaborador.Sum(v => v.HorasRealizadas);
            decimal? custo = veCusto ? doColaborador.Where(v => controla[v.ProjetoId]).Sum(v => v.CustoPlanejado) : null;

            return new ColaboradorDoVinculoDto(
                c.Id, c.Nome, c.Funcao, veCusto ? c.CustoHora : null, planejadas, realizadas, planejadas - realizadas, custo);
        }).ToList();

        var horasPlanejadas = vinculos.Sum(v => v.HorasPlanejadas);
        var horasRealizadas = vinculos.Sum(v => v.HorasRealizadas);

        return new VinculosMatrizDto(
            projetosDto, colaboradoresDto, vinculosDto, horasPlanejadas, horasRealizadas, horasPlanejadas - horasRealizadas,
            pagina, tamanho, total);
    }

    public async Task<VinculoDto> SalvarAsync(SalvarVinculoCommand comando, CancellationToken cancellationToken = default)
    {
        var projeto = await ObterProjetoGerenciavelAsync(comando.ProjetoId, cancellationToken);
        var membro = await ObterMembroElegivelAsync(comando.ParceiroId, projeto, cancellationToken);

        var existente = await planejamentoRepository.GetDoParceiroNoProjetoAsync(projeto.OrganizacaoId, projeto.Id, membro.Id, cancellationToken);

        if (existente is null)
        {
            existente = PlanejamentoProjeto.Create(
                projeto.OrganizacaoId, projeto.Id, membro.Id, comando.QuantidadeHorasParceiro, membro.CustoHora, comando.CustoHoraParceiroEspecifico);
            await planejamentoRepository.AddAsync(existente, cancellationToken);
        }
        else
        {
            existente.Atualizar(comando.QuantidadeHorasParceiro, comando.CustoHoraParceiroEspecifico, membro.CustoHora);
            await planejamentoRepository.UpdateAsync(existente, cancellationToken);
        }

        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterDtoAsync(existente.Id, projeto, cancellationToken);
    }

    public async Task<VinculoDto> AtivarAsync(Guid vinculoId, CancellationToken cancellationToken = default)
    {
        var (vinculo, projeto) = await ObterVinculoGerenciavelAsync(vinculoId, cancellationToken);

        vinculo.Ativar();
        await planejamentoRepository.UpdateAsync(vinculo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterDtoAsync(vinculo.Id, projeto, cancellationToken);
    }

    public async Task<VinculoDto> InativarAsync(Guid vinculoId, CancellationToken cancellationToken = default)
    {
        var (vinculo, projeto) = await ObterVinculoGerenciavelAsync(vinculoId, cancellationToken);

        vinculo.Inativar();
        await planejamentoRepository.UpdateAsync(vinculo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await ObterDtoAsync(vinculo.Id, projeto, cancellationToken);
    }

    public async Task<ResultadoDoLoteDto> VincularEmLoteAsync(VincularEmLoteCommand comando, CancellationToken cancellationToken = default)
    {
        var pares = MontarPares(comando);
        var itens = new List<ResultadoDoLoteItemDto>();
        var criados = new List<(Guid ProjetoId, Guid ParceiroId, PlanejamentoProjeto Vinculo, Projeto Projeto)>();

        foreach (var (projetoId, parceiroId) in pares)
        {
            try
            {
                var projeto = await ObterProjetoGerenciavelAsync(projetoId, cancellationToken);
                var membro = await ObterMembroElegivelAsync(parceiroId, projeto, cancellationToken);

                var existente = await planejamentoRepository.GetDoParceiroNoProjetoAsync(projeto.OrganizacaoId, projeto.Id, membro.Id, cancellationToken);

                if (existente is not null)
                {
                    itens.Add(new ResultadoDoLoteItemDto(projetoId, parceiroId, "JaExistia", null, null));
                    continue;
                }

                var novo = PlanejamentoProjeto.Create(
                    projeto.OrganizacaoId, projeto.Id, membro.Id, comando.QuantidadeHorasParceiro, membro.CustoHora, comando.CustoHoraParceiroEspecifico);
                await planejamentoRepository.AddAsync(novo, cancellationToken);
                criados.Add((projetoId, parceiroId, novo, projeto));
            }
            catch (DomainException ex)
            {
                itens.Add(new ResultadoDoLoteItemDto(projetoId, parceiroId, "Erro", ex.Message, null));
            }
        }

        if (criados.Count > 0)
            await unitOfWork.SalvarAsync(cancellationToken);

        foreach (var (projetoId, parceiroId, vinculo, projeto) in criados)
            itens.Add(new ResultadoDoLoteItemDto(projetoId, parceiroId, "Criado", null, await ObterDtoAsync(vinculo.Id, projeto, cancellationToken)));

        return new ResultadoDoLoteDto(
            itens.Count(i => i.Resultado == "Criado"), itens.Count(i => i.Resultado == "JaExistia"), itens.Count(i => i.Resultado == "Erro"), itens);
    }

    private bool PodeVerCusto => tenantContext.Perfil == PerfilUsuario.Administrador;

    private static IReadOnlyList<(Guid ProjetoId, Guid ParceiroId)> MontarPares(VincularEmLoteCommand comando)
    {
        var projetos = comando.ProjetoIds.Distinct().ToList();
        var parceiros = comando.ParceiroIds.Distinct().ToList();

        if (comando.Modo == ModoDoLote.ColaboradoresEmUmProjeto)
        {
            if (projetos.Count != 1 || parceiros.Count == 0)
                throw new DomainException("Informe um projeto e ao menos um colaborador.");
        }
        else if (parceiros.Count != 1 || projetos.Count == 0)
        {
            throw new DomainException("Informe um colaborador e ao menos um projeto.");
        }

        return projetos.SelectMany(p => parceiros.Select(c => (p, c))).ToList();
    }

    private async Task<IReadOnlyCollection<Guid>?> ProjetosPermitidosAsync(CancellationToken cancellationToken)
    {
        if (tenantContext.Perfil == PerfilUsuario.Administrador)
            return null;

        if (tenantContext.Perfil != PerfilUsuario.Gestor || tenantContext.ParceiroId is not { } parceiroId)
            throw new AcessoNegadoException("Você não tem acesso aos vínculos da equipe.");

        var gerenciados = await projetoGerenteRepository.ListarProjetosDoGerenteAsync(parceiroId, cancellationToken);
        var principais = await projetoRepository.SearchAsync(new FiltroProjeto(null, null, null, parceiroId), cancellationToken);

        return gerenciados.Concat(principais.Select(p => p.Id)).Distinct().ToList();
    }

    private async Task<Projeto> ObterProjetoGerenciavelAsync(Guid projetoId, CancellationToken cancellationToken)
    {
        var projeto = await projetoRepository.GetByIdAsync(projetoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Projeto não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        var permitidos = await ProjetosPermitidosAsync(cancellationToken);

        if (permitidos is not null && !permitidos.Contains(projeto.Id))
            throw new AcessoNegadoException("Você só pode gerenciar vínculos dos projetos em que é gerente.");

        if (!projeto.Ativo)
            throw new DomainException("Não é possível vincular pessoas a um projeto inativo.");

        return projeto;
    }

    private async Task<(PlanejamentoProjeto Vinculo, Projeto Projeto)> ObterVinculoGerenciavelAsync(Guid vinculoId, CancellationToken cancellationToken)
    {
        var vinculo = await planejamentoRepository.GetByIdAsync(vinculoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Vínculo não encontrado.");

        var projeto = await projetoRepository.GetByIdAsync(vinculo.ProjetoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Projeto não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(projeto.OrganizacaoId);

        var permitidos = await ProjetosPermitidosAsync(cancellationToken);

        if (permitidos is not null && !permitidos.Contains(projeto.Id))
            throw new AcessoNegadoException("Você só pode gerenciar vínculos dos projetos em que é gerente.");

        return (vinculo, projeto);
    }

    private async Task<Parceiro> ObterMembroElegivelAsync(Guid parceiroId, Projeto projeto, CancellationToken cancellationToken)
    {
        var membro = await parceiroRepository.GetByIdAsync(parceiroId, cancellationToken);

        if (membro is null || membro.OrganizacaoId != projeto.OrganizacaoId)
            throw new DomainException("Membro não encontrado nesta organização.");

        if (!membro.PossuiAcesso)
            throw new DomainException("Esta pessoa ainda não tem acesso à organização. Envie um convite para ela.");

        if (!membro.Ativo)
            throw new DomainException("Este membro está inativo na organização.");

        if (membro.EhAdministrativo)
            throw new DomainException("Vínculos com função Administrativo não apontam horas.");

        return membro;
    }

    private async Task<VinculoDto> ObterDtoAsync(Guid vinculoId, Projeto projeto, CancellationToken cancellationToken)
    {
        var vinculo = await vinculoRepository.ObterVinculoAsync(vinculoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Vínculo não encontrado.");
        var tipo = await tipoDeProjetoRepository.GetByIdAsync(projeto.TipoDeProjetoId, cancellationToken);

        return MontarDto(vinculo, tipo?.ControlaCustoEVenda ?? false, PodeVerCusto);
    }

    private static VinculoDto MontarDto(VinculoDaMatriz v, bool controlaCusto, bool veCusto)
    {
        var efetivo = v.CustoHoraEspecifico is > 0 ? v.CustoHoraEspecifico.Value : v.CustoHoraMembro;

        return new VinculoDto(
            v.Id, v.ProjetoId, v.ParceiroId, v.HorasPlanejadas, v.HorasRealizadas, v.HorasPlanejadas - v.HorasRealizadas,
            veCusto ? v.CustoHoraEspecifico : null, veCusto ? efetivo : null, veCusto && controlaCusto ? v.CustoPlanejado : null, v.Ativo);
    }
}
