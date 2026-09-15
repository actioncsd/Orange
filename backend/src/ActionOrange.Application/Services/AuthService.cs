using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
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
    ITokenGenerator tokenGenerator,
    IUnitOfWork unitOfWork,
    IMapper mapper) : IAuthService
{
    public async Task<LoginResultDto> LoginAsync(LoginCommand comando, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarioRepository.GetByEmailAsync(comando.Email.Trim().ToLowerInvariant(), cancellationToken);

        if (usuario is null || !usuario.Ativo || !passwordHasher.Verify(comando.Senha, usuario.SenhaHash))
            throw new DomainException("Email ou senha inválidos.");

        var vinculos = await parceiroRepository.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, cancellationToken);

        if (vinculos.Count == 0 && !usuario.EhAdminPlataforma)
            throw new DomainException("Seu acesso não está vinculado a nenhuma organização ativa.");

        var membroAtivo = vinculos.FirstOrDefault(v => v.OrganizacaoId == usuario.UltimaOrganizacaoId) ?? vinculos.FirstOrDefault();

        if (membroAtivo is not null && membroAtivo.OrganizacaoId != usuario.UltimaOrganizacaoId)
        {
            usuario.RegistrarAcesso(membroAtivo.OrganizacaoId);
            await usuarioRepository.UpdateAsync(usuario, cancellationToken);
            await unitOfWork.SalvarAsync(cancellationToken);
        }

        var token = tokenGenerator.Generate(usuario, membroAtivo);

        return new LoginResultDto(token.Token, token.ExpiraEm, UsuarioDto.De(usuario, membroAtivo));
    }

    public async Task<CadastroOrganizacaoResultDto> CadastrarOrganizacaoAsync(CadastrarOrganizacaoCommand comando, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(comando.Senha) || comando.Senha.Length < 8)
            throw new DomainException("A senha deve ter no mínimo 8 caracteres.");

        var emailAdministrador = Email.Create(comando.EmailAdministrador).Value;

        if (await usuarioRepository.GetByEmailAsync(emailAdministrador, cancellationToken) is not null)
            throw new DomainException("Já existe um usuário cadastrado com este email.");

        if (await organizacaoRepository.ExisteComCnpjAsync(comando.Cnpj, cancellationToken))
            throw new DomainException("Já existe uma organização cadastrada com este CNPJ.");

        var dados = EnderecoContato.Create(
            comando.Nome, comando.RazaoSocial, comando.Endereco, comando.Bairro,
            comando.Cidade, comando.Cep, comando.Uf, comando.Email, comando.Telefone);

        var organizacao = Organizacao.Create(comando.Cnpj, dados, comando.PercentualImposto);
        var usuario = Usuario.Create(comando.NomeAdministrador, emailAdministrador, passwordHasher.Hash(comando.Senha));

        // Quem cria a organização entra como membro Administrador (função administrativa: não aponta horas).
        var administrador = Parceiro.Create(
            organizacao.Id, NomeDoMembro(comando.NomeAdministrador), cpf: null, TipoContratoParceiro.CltPj8Horas,
            FuncaoParceiro.Administrativo, custoHora: 0m, PerfilUsuario.Administrador, usuario.Id);

        usuario.RegistrarAcesso(organizacao.Id);

        await organizacaoRepository.AddAsync(organizacao, cancellationToken);
        await usuarioRepository.AddAsync(usuario, cancellationToken);
        await parceiroRepository.AddAsync(administrador, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return new CadastroOrganizacaoResultDto(mapper.Map<OrganizacaoDto>(organizacao), UsuarioDto.De(usuario, administrador));
    }

    // O nome do parceiro tem limite menor que o do usuário.
    private static string NomeDoMembro(string nome) => nome.Length <= 40 ? nome : nome[..40];
}
