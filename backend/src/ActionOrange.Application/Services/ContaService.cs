using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class ContaService(
    IContaRepository contaRepository,
    IOrganizacaoRepository organizacaoRepository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IContaService
{
    public async Task<ContaDto> CreateAsync(CriarContaCommand comando, CancellationToken cancellationToken = default)
    {
        var organizacao = await organizacaoRepository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        var dados = EnderecoContato.Create(
            comando.Nome, comando.RazaoSocial, comando.Endereco, comando.Bairro,
            comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone);

        if (await contaRepository.ExisteComCnpjAsync(comando.Cnpj, cancellationToken))
            throw new DomainException("Já existe uma conta com este CNPJ nesta organização.");

        var conta = Conta.Create(organizacao.Id, comando.Cnpj, dados);

        await contaRepository.AddAsync(conta, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<ContaDto> UpdateAsync(Guid id, AtualizarContaCommand comando, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(id, cancellationToken);

        var dados = EnderecoContato.Create(
            comando.Nome, comando.RazaoSocial, comando.Endereco, comando.Bairro,
            comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone);

        conta.Update(dados);

        await contaRepository.UpdateAsync(conta, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<ContaDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(id, cancellationToken);

        conta.Ativar();
        await contaRepository.UpdateAsync(conta, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<ContaDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var conta = await ObterContaDoTenantAsync(id, cancellationToken);

        conta.Inativar();
        await contaRepository.UpdateAsync(conta, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<ContaDto>(conta);
    }

    public async Task<IReadOnlyList<ContaDto>> SearchAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default)
    {
        var filtro = mapper.Map<FiltroConta>(query) with { OrganizacaoId = tenantContext.OrganizacaoId };
        var contas = await contaRepository.SearchAsync(filtro, cancellationToken);
        return mapper.Map<IReadOnlyList<ContaDto>>(contas);
    }

    private async Task<Conta> ObterContaDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var conta = await contaRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Conta com id '{id}' não encontrada.");

        tenantContext.GarantirAcessoAOrganizacao(conta.OrganizacaoId);

        return conta;
    }
}
