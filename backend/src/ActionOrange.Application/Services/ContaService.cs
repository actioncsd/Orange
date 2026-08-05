using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class ContaService(
    IContaRepository contaRepository,
    IOrganizacaoRepository organizacaoRepository,
    ITenantContext tenantContext,
    IMapper mapper) : IContaService
{
    public async Task<ContaDto> CreateAsync(CriarContaCommand comando, CancellationToken cancellationToken = default)
    {
        var organizacao = await organizacaoRepository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        var conta = Conta.Create(
            organizacao.Id, comando.Cnpj, comando.Nome, comando.RazaoSocial, comando.Endereco,
            comando.Bairro, comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone);

        await contaRepository.AddAsync(conta, cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<ContaDto> UpdateAsync(Guid id, AtualizarContaCommand comando, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(id, cancellationToken);

        conta.Update(
            comando.Nome, comando.RazaoSocial, comando.Endereco,
            comando.Bairro, comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone);

        await contaRepository.UpdateAsync(conta, cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<ContaDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(id, cancellationToken);

        conta.Ativar();
        await contaRepository.UpdateAsync(conta, cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<ContaDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(id, cancellationToken);

        conta.Inativar();
        await contaRepository.UpdateAsync(conta, cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<IReadOnlyList<ContaDto>> SearchAsync(string? busca, bool? ativo, CancellationToken cancellationToken = default)
    {
        // AdminGeral vê o universo de todas as organizações; os demais ficam presos ao próprio tenant.
        Guid? organizacaoId = tenantContext.EhAdminGeral ? null : tenantContext.OrganizacaoId;

        var contas = await contaRepository.SearchAsync(organizacaoId, busca, ativo, cancellationToken);
        return mapper.Map<IReadOnlyList<ContaDto>>(contas);
    }

    /// <summary>Busca a conta e garante — mesmo sob o Global Query Filter — que ela pertence ao tenant do chamador.</summary>
    private async Task<Conta> ObterContaDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Conta com id '{id}' não encontrada.");

        tenantContext.GarantirAcessoAOrganizacao(conta.OrganizacaoId);

        return conta;
    }
}
