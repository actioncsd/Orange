using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

/// <summary>
/// Membro de uma organização: liga um <see cref="Usuario"/> (identidade global) à organização, com perfil de acesso,
/// função, contrato e custo próprios. Parceiros legados sem acesso ainda não têm <see cref="UsuarioId"/>.
/// </summary>
public class Parceiro : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid? UsuarioId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public Cpf? Cpf { get; private set; }
    public PerfilUsuario Perfil { get; private set; }
    public TipoContratoParceiro TipoContrato { get; private set; }
    public FuncaoParceiro Funcao { get; private set; }
    public decimal CustoHora { get; private set; }
    public bool Ativo { get; private set; }
    public DateTime DataEntrada { get; private set; }

    private Parceiro() { }

    private Parceiro(
        Guid id, Guid organizacaoId, Guid? usuarioId, string nome, Cpf? cpf, PerfilUsuario perfil,
        TipoContratoParceiro tipoContrato, FuncaoParceiro funcao, decimal custoHora, bool ativo, DateTime dataEntrada)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        UsuarioId = usuarioId;
        Nome = nome;
        Cpf = cpf;
        Perfil = perfil;
        TipoContrato = tipoContrato;
        Funcao = funcao;
        CustoHora = custoHora;
        Ativo = ativo;
        DataEntrada = dataEntrada;
    }

    public static Parceiro Create(
        Guid organizacaoId, string nome, string? cpf,
        TipoContratoParceiro tipoContrato, FuncaoParceiro funcao, decimal custoHora,
        PerfilUsuario perfil = PerfilUsuario.Colaborador, Guid? usuarioId = null)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O parceiro deve estar vinculado a uma organização.");

        if (usuarioId == Guid.Empty)
            throw new DomainException("Usuário do parceiro inválido.");

        var valorCpf = string.IsNullOrWhiteSpace(cpf) ? null : Cpf.Create(cpf);

        return new Parceiro(
            Guid.NewGuid(), organizacaoId, usuarioId, nome, valorCpf, perfil,
            tipoContrato, funcao, custoHora, ativo: true, DateTime.UtcNow);
    }

    /// <summary>
    /// Vínculo de quem cria a organização: perfil Administrador e função administrativa (não aponta horas nem tem custo).
    /// </summary>
    public static Parceiro CriarAdministradorDaOrganizacao(Guid organizacaoId, Usuario usuario)
        => Create(
            organizacaoId, NomeDoMembro(usuario.Nome), usuario.Cpf?.Value, TipoContratoParceiro.CltPj8Horas,
            FuncaoParceiro.Administrativo, custoHora: 0m, PerfilUsuario.Administrador, usuario.Id);

    /// <summary>Membro criado no aceite de um convite, com as condições definidas por quem convidou.</summary>
    public static Parceiro CriarMembroConvidado(Guid organizacaoId, Usuario usuario, CondicoesDoConvite condicoes)
        => Create(
            organizacaoId, NomeDoMembro(usuario.Nome), usuario.Cpf?.Value, condicoes.TipoContrato,
            condicoes.Funcao, condicoes.CustoHora, condicoes.Perfil, usuario.Id);

    /// <summary>
    /// O convidado assume um parceiro já cadastrado sem acesso (legado): o histórico de alocações e apontamentos é
    /// preservado e as condições do convite passam a valer.
    /// </summary>
    public void AssumirPorConvite(Usuario usuario, CondicoesDoConvite condicoes)
    {
        if (Cpf is not null && usuario.Cpf is not null && Cpf != usuario.Cpf)
            throw new DomainException("O CPF da conta não corresponde ao cadastro do parceiro na organização.");

        VincularUsuario(usuario.Id);
        // Com acesso, o nome passa a ser o da conta: Equipe, Dashboard e Relatórios mostram a mesma pessoa.
        Nome = NomeDoMembro(usuario.Nome);
        Perfil = condicoes.Perfil;
        TipoContrato = condicoes.TipoContrato;
        Funcao = condicoes.Funcao;
        CustoHora = condicoes.CustoHora;
        Ativo = true;
    }

    public static Parceiro Restore(
        Guid id, Guid organizacaoId, Guid? usuarioId, string nome, Cpf? cpf, PerfilUsuario perfil,
        TipoContratoParceiro tipoContrato, FuncaoParceiro funcao, decimal custoHora, bool ativo, DateTime dataEntrada)
        => new(id, organizacaoId, usuarioId, nome, cpf, perfil, tipoContrato, funcao, custoHora, ativo, dataEntrada);

    /// <summary>
    /// Condições do membro na organização, definidas pela gestão. Nome e CPF são da identidade (ou do cadastro legado) e
    /// não mudam aqui.
    /// </summary>
    public void AtualizarCondicoes(PerfilUsuario perfil, FuncaoParceiro funcao, TipoContratoParceiro tipoContrato, decimal custoHora)
    {
        if (!Enum.IsDefined(perfil) || !Enum.IsDefined(funcao) || !Enum.IsDefined(tipoContrato))
            throw new DomainException("Condições do membro inválidas.");

        if (custoHora < 0)
            throw new DomainException("Custo hora não pode ser negativo.");

        Perfil = perfil;
        Funcao = funcao;
        TipoContrato = tipoContrato;
        CustoHora = custoHora;
    }

    /// <summary>Dá acesso ao parceiro, ligando-o à identidade do usuário. Um parceiro só pertence a um usuário.</summary>
    public void VincularUsuario(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty)
            throw new DomainException("Usuário do parceiro inválido.");

        if (UsuarioId is not null && UsuarioId != usuarioId)
            throw new DomainException("Este parceiro já está vinculado a outro usuário.");

        UsuarioId = usuarioId;
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    /// <summary>Membro com login: parceiros legados cadastrados sem acesso só entram na organização por convite.</summary>
    public bool PossuiAcesso => UsuarioId is not null;

    /// <summary>Conta para a regra de que a organização precisa de pelo menos um Administrador ativo.</summary>
    public bool EhAdministradorAtivo => Ativo && PossuiAcesso && Perfil == PerfilUsuario.Administrador;

    public bool EhAdministrativo => Funcao == FuncaoParceiro.Administrativo;

    public bool EhGerente => Funcao == FuncaoParceiro.GerenteDeProjetos;

    // O nome do parceiro tem limite menor que o do usuário.
    private static string NomeDoMembro(string nome) => nome.Length <= 40 ? nome : nome[..40];
}
