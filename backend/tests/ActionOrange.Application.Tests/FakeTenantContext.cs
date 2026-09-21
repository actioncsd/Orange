using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Tests;

public sealed class FakeTenantContext(
    Guid? organizacaoId = null,
    Guid? parceiroId = null,
    PerfilUsuario? perfil = PerfilUsuario.Administrador,
    bool ehAdminPlataforma = false,
    Guid? usuarioId = null) : ITenantContext
{
    public Guid? UsuarioId { get; } = usuarioId ?? Guid.NewGuid();
    public Guid OrganizacaoId { get; } = organizacaoId ?? Guid.NewGuid();
    public Guid? ParceiroId { get; } = parceiroId;
    public PerfilUsuario? Perfil { get; } = perfil;
    public bool EhAdminPlataforma { get; } = ehAdminPlataforma;
}
