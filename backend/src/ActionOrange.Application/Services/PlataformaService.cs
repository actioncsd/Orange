using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Services;

/// <summary>
/// Suspender uma organização corta o acesso de todos os membros a ela: o login deixa de oferecê-la, as sessões abertas
/// caem na próxima validação e convites pendentes não podem ser aceitos. Os dados continuam intactos para a reativação.
/// </summary>
public class PlataformaService(
    IPlataformaRepository plataformaRepository,
    IOrganizacaoRepository organizacaoRepository,
    IUnitOfWork unitOfWork) : IPlataformaService
{
    public async Task<IReadOnlyList<OrganizacaoPlataformaDto>> ListarOrganizacoesAsync(
        BuscarOrganizacoesPlataformaQuery query, CancellationToken cancellationToken = default)
    {
        var organizacoes = await plataformaRepository.ListarOrganizacoesAsync(
            new FiltroOrganizacoesPlataforma(query.Busca, query.Ativo), cancellationToken);

        return organizacoes.Select(MontarDto).ToList();
    }

    public async Task<OrganizacaoPlataformaDetalheDto> ObterOrganizacaoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var resumo = await ObterResumoAsync(id, cancellationToken);
        var administradores = await plataformaRepository.ListarAdministradoresAsync(id, cancellationToken);

        return new OrganizacaoPlataformaDetalheDto(
            MontarDto(resumo), administradores.Select(a => new AdministradorOrganizacaoDto(a.Nome, a.Email, a.Ativo)).ToList());
    }

    public async Task<OrganizacaoPlataformaDto> SuspenderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var organizacao = await ObterOrganizacaoParaAlterarAsync(id, cancellationToken);

        if (!organizacao.Ativo)
            throw new DomainException("Esta organização já está suspensa.");

        organizacao.Suspender();
        return await SalvarAsync(organizacao, cancellationToken);
    }

    public async Task<OrganizacaoPlataformaDto> ReativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var organizacao = await ObterOrganizacaoParaAlterarAsync(id, cancellationToken);

        if (organizacao.Ativo)
            throw new DomainException("Esta organização já está ativa.");

        organizacao.Reativar();
        return await SalvarAsync(organizacao, cancellationToken);
    }

    private async Task<OrganizacaoPlataformaDto> SalvarAsync(Organizacao organizacao, CancellationToken cancellationToken)
    {
        await organizacaoRepository.UpdateAsync(organizacao, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return MontarDto(await ObterResumoAsync(organizacao.Id, cancellationToken));
    }

    private async Task<Organizacao> ObterOrganizacaoParaAlterarAsync(Guid id, CancellationToken cancellationToken)
        => await organizacaoRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Organização não encontrada.");

    private async Task<ResumoOrganizacaoPlataforma> ObterResumoAsync(Guid id, CancellationToken cancellationToken)
        => await plataformaRepository.ObterOrganizacaoAsync(id, cancellationToken)
            ?? throw new RecursoNaoEncontradoException("Organização não encontrada.");

    private static OrganizacaoPlataformaDto MontarDto(ResumoOrganizacaoPlataforma o) => new(
        o.Id, o.Nome, o.RazaoSocial, o.Cnpj, o.Email, o.Telefone, o.Cidade, o.Uf, o.Ativo,
        o.MembrosAtivos, o.AdministradoresAtivos, o.ProjetosAtivos, o.UltimoApontamento);
}
