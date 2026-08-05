using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class OrganizacaoService(IOrganizacaoRepository repository, ITenantContext tenantContext, IMapper mapper) : IOrganizacaoService
{
    public async Task<OrganizacaoDto> CreateAsync(CriarOrganizacaoCommand comando, CancellationToken cancellationToken = default)
    {
        var organizacao = Organizacao.Create(
            comando.Cnpj, comando.Nome, comando.RazaoSocial, comando.Endereco, comando.Bairro,
            comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone, comando.PercentualImposto);

        await repository.AddAsync(organizacao, cancellationToken);

        return mapper.Map<OrganizacaoDto>(organizacao);
    }

    public async Task<OrganizacaoDto> UpdateAsync(Guid id, AtualizarOrganizacaoCommand comando, CancellationToken cancellationToken = default)
    {
        tenantContext.GarantirAcessoAOrganizacao(id);

        var organizacao = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        organizacao.Update(
            comando.Nome, comando.RazaoSocial, comando.Endereco, comando.Bairro,
            comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone, comando.PercentualImposto);

        await repository.UpdateAsync(organizacao, cancellationToken);

        return mapper.Map<OrganizacaoDto>(organizacao);
    }

    public async Task<IReadOnlyList<OrganizacaoDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var organizacoes = await repository.GetAllAsync(cancellationToken);
        return mapper.Map<IReadOnlyList<OrganizacaoDto>>(organizacoes);
    }

    public async Task<OrganizacaoDto> GetAtualAsync(CancellationToken cancellationToken = default)
    {
        var organizacao = await repository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        return mapper.Map<OrganizacaoDto>(organizacao);
    }
}
