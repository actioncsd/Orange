using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class ParceiroService(
    IParceiroRepository parceiroRepository,
    IOrganizacaoRepository organizacaoRepository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IParceiroService
{
    public async Task<ParceiroDto> CreateAsync(CriarParceiroCommand comando, CancellationToken cancellationToken = default)
    {
        var organizacao = await organizacaoRepository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        if (await parceiroRepository.ExisteComCpfAsync(organizacao.Id, comando.Cpf, cancellationToken))
            throw new DomainException("Já existe um parceiro cadastrado com este CPF nesta organização.");

        var parceiro = Parceiro.Create(organizacao.Id, comando.Nome, comando.Cpf, comando.TipoContrato, comando.Funcao, comando.CustoHora);
        await parceiroRepository.AddAsync(parceiro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<ParceiroDto> UpdateAsync(Guid id, AtualizarParceiroCommand comando, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroDoTenantAsync(id, cancellationToken);

        parceiro.Update(comando.Nome, comando.TipoContrato, comando.Funcao, comando.CustoHora);
        await parceiroRepository.UpdateAsync(parceiro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<ParceiroDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroDoTenantAsync(id, cancellationToken);

        parceiro.Ativar();
        await parceiroRepository.UpdateAsync(parceiro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<ParceiroDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroDoTenantAsync(id, cancellationToken);

        parceiro.Inativar();
        await parceiroRepository.UpdateAsync(parceiro, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<IReadOnlyList<ParceiroDto>> SearchAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default)
    {
        var filtro = mapper.Map<FiltroParceiro>(query) with { OrganizacaoId = tenantContext.OrganizacaoId };
        var parceiros = await parceiroRepository.SearchAsync(filtro, cancellationToken);
        return mapper.Map<IReadOnlyList<ParceiroDto>>(parceiros);
    }

    private async Task<Parceiro> ObterParceiroDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var parceiro = await parceiroRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Parceiro com id '{id}' não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(parceiro.OrganizacaoId);

        return parceiro;
    }
}
