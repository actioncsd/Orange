using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class OrganizacaoService(
    IOrganizacaoRepository repository,
    IUsuarioRepository usuarioRepository,
    IParceiroRepository parceiroRepository,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IOrganizacaoService
{
    /// <summary>Qualquer usuário autenticado pode criar uma organização; quem cria entra nela como Administrador.</summary>
    public async Task<OrganizacaoDto> CreateAsync(CriarOrganizacaoCommand comando, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarioRepository.GetByIdAsync(tenantContext.UsuarioId ?? Guid.Empty, cancellationToken)
            ?? throw new DomainException("Usuário não encontrado.");

        if (await repository.ExisteComCnpjAsync(comando.Cnpj, cancellationToken))
            throw new DomainException("Já existe uma organização cadastrada com este CNPJ.");

        var organizacao = mapper.Map<Organizacao>(comando);
        var administrador = Parceiro.CriarAdministradorDaOrganizacao(organizacao.Id, usuario);

        await repository.AddAsync(organizacao, cancellationToken);
        await parceiroRepository.AddAsync(administrador, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<OrganizacaoDto>(organizacao);
    }

    public async Task<OrganizacaoDto> UpdateAsync(Guid id, AtualizarOrganizacaoCommand comando, CancellationToken cancellationToken = default)
    {
        // Organização é um cadastro da plataforma (não um dado de tenant): o admin da plataforma pode editar qualquer uma.
        if (!tenantContext.EhAdminPlataforma)
            tenantContext.GarantirAcessoAOrganizacao(id);

        var organizacao = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        var dados = EnderecoContato.Create(
            comando.Nome, comando.RazaoSocial, comando.Endereco, comando.Bairro,
            comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone);

        organizacao.Update(dados, comando.PercentualImposto);

        await repository.UpdateAsync(organizacao, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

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
