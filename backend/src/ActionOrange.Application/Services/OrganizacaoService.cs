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
    IProjetoRepository projetoRepository,
    ITipoDeProjetoRepository tipoDeProjetoRepository,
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
        // Só a própria organização ativa. O backoffice da plataforma não edita cadastros: apenas suspende e reativa.
        tenantContext.GarantirAcessoAOrganizacao(id);

        var organizacao = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        var dados = EnderecoContato.Create(
            comando.Nome, comando.RazaoSocial, comando.Endereco, comando.Bairro,
            comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone);

        var percentualAnterior = organizacao.PercentualImposto;

        organizacao.Update(dados, comando.PercentualImposto);

        await repository.UpdateAsync(organizacao, cancellationToken);
        await RecalcularImpostosDosProjetosAsync(organizacao, percentualAnterior, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<OrganizacaoDto>(organizacao);
    }

    /// <summary>Impostos e margem usam o % imposto vigente: projetos de tipos que controlam custo e venda são recalculados quando ele muda.</summary>
    private async Task RecalcularImpostosDosProjetosAsync(Organizacao organizacao, decimal percentualAnterior, CancellationToken cancellationToken)
    {
        if (organizacao.PercentualImposto == percentualAnterior)
            return;

        var tiposQueControlam = (await tipoDeProjetoRepository.ListarAsync(null, cancellationToken))
            .Where(t => t.ControlaCustoEVenda)
            .Select(t => t.Id)
            .ToHashSet();

        if (tiposQueControlam.Count == 0)
            return;

        var projetos = await projetoRepository.ListarDaOrganizacaoAsync(organizacao.Id, cancellationToken);

        foreach (var projeto in projetos.Where(p => tiposQueControlam.Contains(p.TipoDeProjetoId)))
        {
            projeto.RecalcularImpostosEMargem(organizacao.PercentualImposto);
            await projetoRepository.UpdateAsync(projeto, cancellationToken);
        }
    }

    public async Task<OrganizacaoDto> GetAtualAsync(CancellationToken cancellationToken = default)
    {
        var organizacao = await repository.GetByIdAsync(tenantContext.OrganizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        return mapper.Map<OrganizacaoDto>(organizacao);
    }
}
