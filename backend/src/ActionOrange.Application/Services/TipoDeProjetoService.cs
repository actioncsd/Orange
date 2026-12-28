using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

public class TipoDeProjetoService(
    ITipoDeProjetoRepository repository,
    ITipoGerenteRepository tipoGerenteRepository,
    IProjetoRepository projetoRepository,
    IOrganizacaoRepository organizacaoRepository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext) : ITipoDeProjetoService
{
    private const int NumeroMaximo = 99999;

    public async Task<IReadOnlyList<TipoDeProjetoDto>> ListarAsync(bool? ativo, CancellationToken cancellationToken = default)
    {
        var tipos = await repository.ListarAsync(ativo, cancellationToken);
        var nomes = await NomesDosTiposDeGerenteAsync(cancellationToken);
        var comProjetos = await repository.ListarComProjetosAsync(cancellationToken);
        var resultado = new List<TipoDeProjetoDto>();

        foreach (var tipo in tipos)
            resultado.Add(await MontarDtoAsync(tipo, nomes, comProjetos.Contains(tipo.Id), cancellationToken));

        return resultado;
    }

    public async Task<TipoDeProjetoDto> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterDoTenantAsync(id, cancellationToken);
        return await MontarDtoAsync(tipo, cancellationToken);
    }

    public async Task<TipoDeProjetoDto> CreateAsync(CriarTipoDeProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var gerentes = comando.Gerentes.Select(g => (g.TipoGerenteId, g.Obrigatorio)).ToList();
        var tipo = TipoDeProjeto.Create(tenantContext.OrganizacaoId, comando.Nome, comando.Sigla, comando.ControlaCustoEVenda, gerentes);

        await GarantirUnicidadeAsync(tipo, null, cancellationToken);
        await GarantirTiposDeGerenteAtivosAsync(gerentes.Select(g => g.TipoGerenteId), new HashSet<Guid>(), cancellationToken);

        await repository.AddAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await MontarDtoAsync(tipo, cancellationToken);
    }

    public async Task<TipoDeProjetoDto> UpdateAsync(Guid id, AtualizarTipoDeProjetoCommand comando, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterDoTenantAsync(id, cancellationToken);
        var jaVinculados = tipo.Gerentes.Select(g => g.TipoGerenteId).ToHashSet();
        var gerentes = comando.Gerentes.Select(g => (g.TipoGerenteId, g.Obrigatorio)).ToList();
        var possuiProjetos = await repository.PossuiProjetosAsync(tipo.Id, cancellationToken);
        var controlavaCustoEVenda = tipo.ControlaCustoEVenda;

        tipo.Atualizar(comando.Nome, comando.Sigla, comando.ControlaCustoEVenda, possuiProjetos, gerentes);

        await GarantirUnicidadeAsync(tipo, tipo.Id, cancellationToken);
        await GarantirTiposDeGerenteAtivosAsync(gerentes.Select(g => g.TipoGerenteId), jaVinculados, cancellationToken);

        await repository.UpdateAsync(tipo, cancellationToken);

        if (possuiProjetos && tipo.ControlaCustoEVenda && !controlavaCustoEVenda)
            await RecalcularImpostosDosProjetosAsync(tipo, cancellationToken);

        await unitOfWork.SalvarAsync(cancellationToken);

        return await MontarDtoAsync(tipo, cancellationToken);
    }

    /// <summary>
    /// Projetos de tipos desligados ficam fora do recálculo quando o % imposto da organização muda: ao religar o tipo,
    /// os valores gravados voltam a aparecer e precisam usar o percentual vigente.
    /// </summary>
    private async Task RecalcularImpostosDosProjetosAsync(TipoDeProjeto tipo, CancellationToken cancellationToken)
    {
        var organizacao = await organizacaoRepository.GetByIdAsync(tipo.OrganizacaoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Organização não encontrada.");
        var projetos = await projetoRepository.ListarDaOrganizacaoAsync(tipo.OrganizacaoId, cancellationToken);

        foreach (var projeto in projetos.Where(p => p.TipoDeProjetoId == tipo.Id))
        {
            projeto.RecalcularImpostosEMargem(organizacao.PercentualImposto);
            await projetoRepository.UpdateAsync(projeto, cancellationToken);
        }
    }

    public async Task<TipoDeProjetoDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterDoTenantAsync(id, cancellationToken);

        tipo.Ativar();
        await repository.UpdateAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await MontarDtoAsync(tipo, cancellationToken);
    }

    public async Task<TipoDeProjetoDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterDoTenantAsync(id, cancellationToken);

        tipo.Inativar();
        await repository.UpdateAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return await MontarDtoAsync(tipo, cancellationToken);
    }

    public async Task ExcluirAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterDoTenantAsync(id, cancellationToken);

        if (await repository.PossuiProjetosAsync(tipo.Id, cancellationToken))
            throw new DomainException("Este tipo de projeto está em uso e não pode ser excluído. Inative-o.");

        await repository.RemoveAsync(tipo, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
    }

    public async Task<ProximoCodigoDto> ProximoCodigoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tipo = await ObterDoTenantAsync(id, cancellationToken);
        return new ProximoCodigoDto(await CalcularProximoCodigoAsync(tipo, cancellationToken));
    }

    private async Task<string> CalcularProximoCodigoAsync(TipoDeProjeto tipo, CancellationToken cancellationToken)
    {
        var numero = tipo.UltimoNumero + 1;

        while (numero <= NumeroMaximo && await projetoRepository.ExisteComCodigoAsync(tipo.FormatarCodigo(numero), null, cancellationToken))
            numero++;

        if (numero > NumeroMaximo)
            throw new DomainException("A sequência de códigos deste tipo de projeto chegou ao limite.");

        return tipo.FormatarCodigo(numero);
    }

    private async Task<TipoDeProjeto> ObterDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var tipo = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Tipo de projeto não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(tipo.OrganizacaoId);

        return tipo;
    }

    private async Task GarantirUnicidadeAsync(TipoDeProjeto tipo, Guid? ignorar, CancellationToken cancellationToken)
    {
        if (await repository.ExisteComNomeAsync(tipo.Nome, ignorar, cancellationToken))
            throw new CampoInvalidoException("Nome", "Já existe um tipo de projeto com este nome.");

        if (await repository.ExisteComSiglaAsync(tipo.Sigla, ignorar, cancellationToken))
            throw new CampoInvalidoException("Sigla", "Já existe um tipo de projeto com esta sigla.");
    }

    private async Task GarantirTiposDeGerenteAtivosAsync(
        IEnumerable<Guid> ids, IReadOnlySet<Guid> jaVinculados, CancellationToken cancellationToken)
    {
        foreach (var id in ids.Where(i => !jaVinculados.Contains(i)))
        {
            var tipoGerente = await tipoGerenteRepository.GetByIdAsync(id, cancellationToken);

            if (tipoGerente is null || !tipoGerente.Ativo)
                throw new CampoInvalidoException("Gerentes", "Só é possível vincular tipos de gerente ativos.");
        }
    }

    private async Task<IReadOnlyDictionary<Guid, TipoGerente>> NomesDosTiposDeGerenteAsync(CancellationToken cancellationToken)
        => (await tipoGerenteRepository.ListarAsync(null, cancellationToken)).ToDictionary(t => t.Id);

    private async Task<TipoDeProjetoDto> MontarDtoAsync(TipoDeProjeto tipo, CancellationToken cancellationToken)
    {
        var nomes = await NomesDosTiposDeGerenteAsync(cancellationToken);
        var possuiProjetos = await repository.PossuiProjetosAsync(tipo.Id, cancellationToken);

        return await MontarDtoAsync(tipo, nomes, possuiProjetos, cancellationToken);
    }

    private async Task<TipoDeProjetoDto> MontarDtoAsync(
        TipoDeProjeto tipo, IReadOnlyDictionary<Guid, TipoGerente> nomes, bool possuiProjetos, CancellationToken cancellationToken)
    {
        var gerentes = tipo.Gerentes
            .Select(g => new GerenteDoTipoDto(
                g.TipoGerenteId,
                nomes.TryGetValue(g.TipoGerenteId, out var tipoGerente) ? tipoGerente.Nome : string.Empty,
                g.Obrigatorio,
                tipoGerente?.Ativo ?? false))
            .OrderByDescending(g => g.Obrigatorio)
            .ThenBy(g => g.TipoGerenteNome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var proximo = await CalcularProximoCodigoAsync(tipo, cancellationToken);

        return new TipoDeProjetoDto(tipo.Id, tipo.Nome, tipo.Sigla, tipo.ControlaCustoEVenda, proximo, tipo.Ativo, possuiProjetos, gerentes);
    }
}
