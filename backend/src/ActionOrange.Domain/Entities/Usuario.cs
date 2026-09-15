using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

/// <summary>
/// Identidade global da pessoa na plataforma (login). O vínculo com cada organização — perfil de acesso,
/// função, contrato e custo — fica no <see cref="Parceiro"/> (membro da organização).
/// </summary>
public class Usuario
{
    public Guid Id { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;
    public Cpf? Cpf { get; private set; }
    public string SenhaHash { get; private set; } = string.Empty;
    public bool EhAdminPlataforma { get; private set; }
    public Guid? UltimaOrganizacaoId { get; private set; }
    public Guid SecurityStamp { get; private set; }
    public bool Ativo { get; private set; }

    private Usuario() { }

    private Usuario(Guid id, string nome, Email email, Cpf? cpf, string senhaHash, bool ehAdminPlataforma, bool ativo)
    {
        Id = id;
        Nome = nome;
        Email = email;
        Cpf = cpf;
        SenhaHash = senhaHash;
        EhAdminPlataforma = ehAdminPlataforma;
        SecurityStamp = Guid.NewGuid();
        Ativo = ativo;
    }

    public static Usuario Create(string nome, string email, string senhaHash, string? cpf = null)
        => Criar(nome, email, senhaHash, cpf, ehAdminPlataforma: false);

    public static Usuario CriarAdminPlataforma(string nome, string email, string senhaHash)
        => Criar(nome, email, senhaHash, cpf: null, ehAdminPlataforma: true);

    public static Usuario Restore(
        Guid id, string nome, Email email, Cpf? cpf, string senhaHash, bool ehAdminPlataforma,
        Guid? ultimaOrganizacaoId, Guid securityStamp, bool ativo)
    {
        var usuario = new Usuario(id, nome, email, cpf, senhaHash, ehAdminPlataforma, ativo);
        usuario.UltimaOrganizacaoId = ultimaOrganizacaoId;
        usuario.SecurityStamp = securityStamp;
        return usuario;
    }

    public void AtualizarNome(string nome)
    {
        GarantirNome(nome);
        Nome = nome;
    }

    /// <summary>Define o CPF somente se ainda não informado; o CPF de uma identidade não muda.</summary>
    public void DefinirCpf(string cpf)
    {
        var novoCpf = Cpf.Create(cpf);

        if (Cpf is not null && Cpf != novoCpf)
            throw new DomainException("O CPF do usuário já foi informado e não pode ser alterado.");

        Cpf = novoCpf;
    }

    public void RegistrarAcesso(Guid organizacaoId)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("Organização de acesso inválida.");

        UltimaOrganizacaoId = organizacaoId;
    }

    /// <summary>Invalida todas as sessões abertas da identidade (ex.: troca de senha, inativação do usuário).</summary>
    public void RenovarSecurityStamp() => SecurityStamp = Guid.NewGuid();

    public void Ativar() => Ativo = true;

    public void Inativar()
    {
        Ativo = false;
        RenovarSecurityStamp();
    }

    private static Usuario Criar(string nome, string email, string senhaHash, string? cpf, bool ehAdminPlataforma)
    {
        GarantirNome(nome);

        if (string.IsNullOrWhiteSpace(senhaHash))
            throw new DomainException("Senha do usuário é obrigatória.");

        var valorCpf = string.IsNullOrWhiteSpace(cpf) ? null : Cpf.Create(cpf);

        return new Usuario(Guid.NewGuid(), nome, Email.Create(email), valorCpf, senhaHash, ehAdminPlataforma, ativo: true);
    }

    private static void GarantirNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("Nome do usuário é obrigatório.");
    }
}
