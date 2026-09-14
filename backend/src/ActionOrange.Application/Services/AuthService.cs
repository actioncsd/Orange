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

        var token = tokenGenerator.Generate(usuario);

        return new LoginResultDto(token.Token, token.ExpiraEm, mapper.Map<UsuarioDto>(usuario));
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
        var administrador = Usuario.Create(
            organizacao.Id, null, comando.NomeAdministrador, emailAdministrador, passwordHasher.Hash(comando.Senha), PerfilUsuario.Administrador);

        await unitOfWork.ExecutarEmTransacaoAsync(async () =>
        {
            await organizacaoRepository.AddAsync(organizacao, cancellationToken);
            await usuarioRepository.AddAsync(administrador, cancellationToken);
            return true;
        }, cancellationToken);

        return new CadastroOrganizacaoResultDto(mapper.Map<OrganizacaoDto>(organizacao), mapper.Map<UsuarioDto>(administrador));
    }
}
