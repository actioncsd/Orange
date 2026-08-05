using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class ParceiroService(
    IParceiroRepository parceiroRepository,
    IOrganizacaoRepository organizacaoRepository,
    ITenantContext tenantContext,
    IMapper mapper) : IParceiroService
{
    public async Task<ParceiroDto> CreateAsync(CriarParceiroCommand comando, CancellationToken cancellationToken = default)
    {
        var organizacao = await organizacaoRepository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        var parceiro = Parceiro.Create(organizacao.Id, comando.Nome, comando.Cpf, comando.TipoContrato, comando.Funcao, comando.CustoHora);
        await parceiroRepository.AddAsync(parceiro, cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<ParceiroDto> UpdateAsync(Guid id, AtualizarParceiroCommand comando, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroDoTenantAsync(id, cancellationToken);

        parceiro.Update(comando.Nome, comando.TipoContrato, comando.Funcao, comando.CustoHora);
        await parceiroRepository.UpdateAsync(parceiro, cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<ParceiroDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroDoTenantAsync(id, cancellationToken);

        parceiro.Ativar();
        await parceiroRepository.UpdateAsync(parceiro, cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<ParceiroDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var parceiro = await ObterParceiroDoTenantAsync(id, cancellationToken);

        parceiro.Inativar();
        await parceiroRepository.UpdateAsync(parceiro, cancellationToken);

        return mapper.Map<ParceiroDto>(parceiro);
    }

    public async Task<IReadOnlyList<ParceiroDto>> SearchAsync(string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        // AdminGeral vê o universo de todas as organizações; os demais ficam presos ao próprio tenant.
        Guid? organizacaoId = tenantContext.EhAdminGeral ? null : tenantContext.OrganizacaoId;

        var parceiros = await parceiroRepository.SearchAsync(organizacaoId, busca, ativo, cancellationToken);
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
