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

public class UsuarioService(
    IUsuarioRepository usuarioRepository,
    IOrganizacaoRepository organizacaoRepository,
    IParceiroRepository parceiroRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IMapper mapper) : IUsuarioService
{
    public async Task<UsuarioDto> CreateAsync(CriarUsuarioCommand comando, CancellationToken cancellationToken = default)
    {
        var organizacaoId = tenantContext.OrganizacaoId;

        _ = await organizacaoRepository.GetByIdAsync(organizacaoId, cancellationToken)
            ?? throw new DomainException("Organização não encontrada.");

        if (comando.ParceiroId is not null)
            _ = await parceiroRepository.GetByIdAsync(comando.ParceiroId.Value, cancellationToken)
                ?? throw new DomainException($"Parceiro com id '{comando.ParceiroId}' não encontrado.");

        if (string.IsNullOrWhiteSpace(comando.Senha) || comando.Senha.Length < 8)
            throw new DomainException("A senha deve ter no mínimo 8 caracteres.");

        var emailNormalizado = Email.Create(comando.Email).Value;

        if (await usuarioRepository.GetByEmailAsync(emailNormalizado, cancellationToken) is not null)
            throw new DomainException("Já existe um usuário cadastrado com este email.");

        var usuario = Usuario.Create(organizacaoId, comando.ParceiroId, comando.Nome, emailNormalizado, passwordHasher.Hash(comando.Senha), comando.Perfil);
        await usuarioRepository.AddAsync(usuario, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<UsuarioDto>(usuario);
    }

    public async Task<UsuarioDto> UpdateAsync(Guid id, AtualizarUsuarioCommand comando, CancellationToken cancellationToken = default)
    {
        var usuario = await ObterUsuarioDoTenantAsync(id, cancellationToken);

        if (comando.ParceiroId is not null)
            _ = await parceiroRepository.GetByIdAsync(comando.ParceiroId.Value, cancellationToken)
                ?? throw new DomainException($"Parceiro com id '{comando.ParceiroId}' não encontrado.");

        usuario.Update(comando.ParceiroId, comando.Nome, comando.Perfil);
        await usuarioRepository.UpdateAsync(usuario, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<UsuarioDto>(usuario);
    }

    public async Task<UsuarioDto> AtivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var usuario = await ObterUsuarioDoTenantAsync(id, cancellationToken);

        usuario.Ativar();
        await usuarioRepository.UpdateAsync(usuario, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<UsuarioDto>(usuario);
    }

    public async Task<UsuarioDto> InativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var usuario = await ObterUsuarioDoTenantAsync(id, cancellationToken);

        usuario.Inativar();
        await usuarioRepository.UpdateAsync(usuario, cancellationToken);
        await unitOfWork.SalvarAsync(cancellationToken);

        return mapper.Map<UsuarioDto>(usuario);
    }

    public async Task<IReadOnlyList<UsuarioDto>> SearchAsync(BuscaAtivoQuery query, CancellationToken cancellationToken = default)
    {
        var filtro = mapper.Map<FiltroUsuario>(query) with { OrganizacaoId = tenantContext.OrganizacaoId };
        var usuarios = await usuarioRepository.SearchAsync(filtro, cancellationToken);
        return mapper.Map<IReadOnlyList<UsuarioDto>>(usuarios);
    }

    private async Task<Usuario> ObterUsuarioDoTenantAsync(Guid id, CancellationToken cancellationToken)
    {
        var usuario = await usuarioRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException($"Usuário com id '{id}' não encontrado.");

        tenantContext.GarantirAcessoAOrganizacao(usuario.OrganizacaoId);

        return usuario;
    }
}
