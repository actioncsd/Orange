using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using AutoMapper;

namespace ActionOrange.Application.Services;

public class AuthService(
    IUsuarioRepository usuarioRepository,
    IOrganizacaoRepository organizacaoRepository,
    IPasswordHasher passwordHasher,
    ITokenGenerator tokenGenerator,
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

    public async Task<UsuarioDto> RegisterPrimeiroAdministradorAsync(RegistrarPrimeiroAdministradorCommand comando, CancellationToken cancellationToken = default)
    {
        _ = await organizacaoRepository.GetByIdAsync(comando.OrganizacaoId, cancellationToken)
            ?? throw new DomainException($"Organização com id '{comando.OrganizacaoId}' não encontrada.");

        if (await usuarioRepository.ExisteAlgumUsuarioAsync(comando.OrganizacaoId, cancellationToken))
            throw new DomainException("Esta organização já possui usuários cadastrados. Peça a um administrador para criar seu acesso.");

        if (string.IsNullOrWhiteSpace(comando.Senha) || comando.Senha.Length < 8)
            throw new DomainException("A senha deve ter no mínimo 8 caracteres.");

        var usuario = Usuario.Create(comando.OrganizacaoId, null, comando.Nome, comando.Email, passwordHasher.Hash(comando.Senha), PerfilUsuario.Administrador);
        await usuarioRepository.AddAsync(usuario, cancellationToken);

        return mapper.Map<UsuarioDto>(usuario);
    }
}
