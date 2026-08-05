using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

public class Usuario
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid? ParceiroId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;
    public string SenhaHash { get; private set; } = string.Empty;
    public PerfilUsuario Perfil { get; private set; }
    public bool Ativo { get; private set; }

    private Usuario() { }

    private Usuario(Guid id, Guid organizacaoId, Guid? parceiroId, string nome, Email email, string senhaHash, PerfilUsuario perfil, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ParceiroId = parceiroId;
        Nome = nome;
        Email = email;
        SenhaHash = senhaHash;
        Perfil = perfil;
        Ativo = ativo;
    }

    public static Usuario Create(Guid organizacaoId, Guid? parceiroId, string nome, string email, string senhaHash, PerfilUsuario perfil)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O usuário deve estar vinculado a uma organização.");

        if (string.IsNullOrWhiteSpace(nome) || nome.Length > 60)
            throw new DomainException("Nome do usuário é obrigatório e não pode exceder 60 posições.");

        if (string.IsNullOrWhiteSpace(senhaHash))
            throw new DomainException("Senha do usuário é obrigatória.");

        if (perfil is PerfilUsuario.Colaborador or PerfilUsuario.Gestor && parceiroId is null)
            throw new DomainException("Usuários com perfil Gestor ou Colaborador devem estar vinculados a um Parceiro.");

        return new Usuario(Guid.NewGuid(), organizacaoId, parceiroId, nome, Email.Create(email), senhaHash, perfil, ativo: true);
    }

    public static Usuario Restore(Guid id, Guid organizacaoId, Guid? parceiroId, string nome, Email email, string senhaHash, PerfilUsuario perfil, bool ativo)
        => new(id, organizacaoId, parceiroId, nome, email, senhaHash, perfil, ativo);

    public void Update(Guid? parceiroId, string nome, PerfilUsuario perfil)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Length > 60)
            throw new DomainException("Nome do usuário é obrigatório e não pode exceder 60 posições.");

        if (perfil is PerfilUsuario.Colaborador or PerfilUsuario.Gestor && parceiroId is null)
            throw new DomainException("Usuários com perfil Gestor ou Colaborador devem estar vinculados a um Parceiro.");

        ParceiroId = parceiroId;
        Nome = nome;
        Perfil = perfil;
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;
}
