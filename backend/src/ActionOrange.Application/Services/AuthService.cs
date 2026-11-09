using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class AuthService(
    IUsuarioRepository usuarioRepository,
    IOrganizacaoRepository organizacaoRepository,
    IParceiroRepository parceiroRepository,
    IPasswordHasher passwordHasher,
    ISessaoAutenticada sessao,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IAuthService
{
    public async Task<SessaoDto> LoginAsync(LoginCommand comando, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarioRepository.GetByEmailAsync(comando.Email.Trim().ToLowerInvariant(), cancellationToken);

        if (usuario is null || !usuario.Ativo || !passwordHasher.Verify(comando.Senha, usuario.SenhaHash))
            throw new DomainException("Email ou senha inválidos.");

        var vinculos = await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, cancellationToken);

        if (vinculos.Count == 0 && !usuario.EhAdminPlataforma)
            throw new DomainException("Seu acesso não está vinculado a nenhuma organização ativa.");

        var membroAtivo = vinculos.FirstOrDefault(v => v.OrganizacaoId == usuario.UltimaOrganizacaoId) ?? vinculos.FirstOrDefault();

        if (membroAtivo is not null && membroAtivo.OrganizacaoId != usuario.UltimaOrganizacaoId)
            await RegistrarAcessoAsync(usuario, membroAtivo.OrganizacaoId, cancellationToken);

        await sessao.EntrarAsync(usuario, membroAtivo, cancellationToken);

        return await MontarSessaoAsync(usuario, membroAtivo, vinculos, cancellationToken);
    }

    public async Task<CadastroOrganizacaoResultDto> CadastrarOrganizacaoAsync(CadastrarOrganizacaoCommand comando, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(comando.Senha) || comando.Senha.Length < 8)
            throw new DomainException("A senha deve ter no mínimo 8 caracteres.");

        var emailAdministrador = Email.Create(comando.EmailAdministrador).Value;

        if (await usuarioRepository.GetByEmailAsync(emailAdministrador, cancellationToken) is not null)
            throw new CampoInvalidoException("EmailAdministrador", "Este e-mail já está cadastrado.");

        if (await organizacaoRepository.ExisteComCnpjAsync(comando.Cnpj, cancellationToken))
            throw new CampoInvalidoException("Cnpj", "Já existe uma organização com este CNPJ.");

        var organizacao = Organizacao.CriarSimplificada(comando.Cnpj, comando.Nome, emailAdministrador);
        organizacao.PreencherDadosOpcionais(
            comando.RazaoSocial, comando.Endereco, comando.Bairro, comando.Cidade, comando.Cep, comando.Uf,
            comando.Email, comando.Telefone, comando.PercentualImposto);
        var usuario = Usuario.Create(comando.NomeAdministrador, emailAdministrador, passwordHasher.Hash(comando.Senha));
        var administrador = Parceiro.CriarAdministradorDaOrganizacao(organizacao.Id, usuario);

        usuario.RegistrarAcesso(organizacao.Id);

        await organizacaoRepository.AddAsync(organizacao, cancellationToken);
        await usuarioRepository.AddAsync(usuario, cancellationToken);
        await parceiroRepository.AddAsync(administrador, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        await sessao.EntrarAsync(usuario, administrador, cancellationToken);

        return new CadastroOrganizacaoResultDto(mapper.Map<OrganizacaoDto>(organizacao), UsuarioDto.De(usuario, administrador));
    }

    public async Task<SessaoDto> ObterSessaoAtualAsync(CancellationToken cancellationToken = default)
    {
        var usuario = await ObterUsuarioDaSessaoAsync(cancellationToken);
        var vinculos = await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, cancellationToken);
        var membroAtivo = tenantContext.TemOrganizacaoAtiva
            ? vinculos.FirstOrDefault(v => v.OrganizacaoId == tenantContext.OrganizacaoId)
            : null;

        return await MontarSessaoAsync(usuario, membroAtivo, vinculos, cancellationToken);
    }

    public async Task<SessaoDto> TrocarOrganizacaoAsync(TrocarOrganizacaoCommand comando, CancellationToken cancellationToken = default)
    {
        var usuario = await ObterUsuarioDaSessaoAsync(cancellationToken);
        var vinculos = await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, cancellationToken);

        // A lista já considera só vínculos ativos em organizações não suspensas.
        var membro = vinculos.FirstOrDefault(v => v.OrganizacaoId == comando.OrganizacaoId)
            ?? throw new DomainException("Você não possui acesso ativo a esta organização.");

        await RegistrarAcessoAsync(usuario, membro.OrganizacaoId, cancellationToken);
        await sessao.EntrarAsync(usuario, membro, cancellationToken);

        return await MontarSessaoAsync(usuario, membro, vinculos, cancellationToken);
    }

    public Task SairAsync(CancellationToken cancellationToken = default) => sessao.SairAsync(cancellationToken);

    public async Task<bool> ValidarSessaoAsync(ValidarSessaoQuery query, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarioRepository.GetByIdAsync(query.UsuarioId, cancellationToken);

        if (usuario is null || !usuario.Ativo || usuario.SecurityStamp != query.SecurityStamp)
            return false;

        // Quem perdeu o acesso de admin da plataforma não continua com o backoffice aberto até a sessão expirar.
        if (query.EhAdminPlataforma && !usuario.EhAdminPlataforma)
            return false;

        // Sessão sem organização selecionada só existe para o administrador da plataforma.
        if (query.OrganizacaoId is null)
            return usuario.EhAdminPlataforma;

        var vinculos = await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, cancellationToken);

        return vinculos.Any(v => v.OrganizacaoId == query.OrganizacaoId && v.Id == query.ParceiroId && v.Perfil == query.Perfil);
    }

    private async Task<Usuario> ObterUsuarioDaSessaoAsync(CancellationToken cancellationToken)
    {
        var usuarioId = tenantContext.UsuarioId ?? throw new DomainException("Sessão não encontrada.");

        return await usuarioRepository.GetByIdAsync(usuarioId, cancellationToken)
            ?? throw new DomainException("Sessão não encontrada.");
    }

    private async Task RegistrarAcessoAsync(Usuario usuario, Guid organizacaoId, CancellationToken cancellationToken)
    {
        usuario.RegistrarAcesso(organizacaoId);
        await usuarioRepository.UpdateAsync(usuario, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);
    }

    private async Task<SessaoDto> MontarSessaoAsync(
        Usuario usuario, Parceiro? membroAtivo, IReadOnlyList<Parceiro> vinculos, CancellationToken cancellationToken)
    {
        var organizacoes = await organizacaoRepository.ListarPorIdsAsync(
            vinculos.Select(v => v.OrganizacaoId).Distinct().ToList(), cancellationToken);

        return SessaoDto.De(usuario, membroAtivo, vinculos, organizacoes);
    }
}
