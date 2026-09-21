using System.Security.Cryptography;
using System.Text;
using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

/// <summary>
/// Porta única de entrada numa organização. Quem convida define perfil, função, contrato e custo (e, opcionalmente,
/// a alocação num projeto). O token só é conhecido pelo destinatário do e-mail: aqui fica apenas o hash dele.
/// </summary>
public class Convite : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Email Email { get; private set; } = null!;
    public PerfilUsuario Perfil { get; private set; }
    public FuncaoParceiro Funcao { get; private set; }
    public TipoContratoParceiro TipoContrato { get; private set; }
    public decimal CustoHora { get; private set; }
    public Guid? ProjetoId { get; private set; }
    public int? HorasPlanejadas { get; private set; }
    public decimal? CustoHoraEspecifico { get; private set; }
    /// <summary>Parceiro legado (sem acesso) que passa a pertencer ao convidado, preservando o histórico.</summary>
    public Guid? ParceiroExistenteId { get; private set; }
    public Guid? ConvidadoPorUsuarioId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public StatusConvite Status { get; private set; }
    public DateTime DataEnvio { get; private set; }
    public DateTime DataExpiracao { get; private set; }
    public Guid? UsuarioId { get; private set; }
    public Guid? ParceiroId { get; private set; }

    private Convite() { }

    public static Convite Create(
        Guid organizacaoId, string email, CondicoesDoConvite condicoes, Guid convidadoPorUsuarioId,
        string token, DateTime agora, TimeSpan validade)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O convite deve estar vinculado a uma organização.");

        if (convidadoPorUsuarioId == Guid.Empty)
            throw new DomainException("O convite deve registrar quem convidou.");

        GarantirCondicoesValidas(condicoes);

        var convite = new Convite
        {
            Id = Guid.NewGuid(),
            OrganizacaoId = organizacaoId,
            Email = Email.Create(email),
            Perfil = condicoes.Perfil,
            Funcao = condicoes.Funcao,
            TipoContrato = condicoes.TipoContrato,
            CustoHora = condicoes.CustoHora,
            ProjetoId = condicoes.ProjetoId,
            HorasPlanejadas = condicoes.ProjetoId is null ? null : condicoes.HorasPlanejadas,
            CustoHoraEspecifico = condicoes.ProjetoId is null ? null : condicoes.CustoHoraEspecifico,
            ParceiroExistenteId = condicoes.ParceiroExistenteId,
            ConvidadoPorUsuarioId = convidadoPorUsuarioId,
            Status = StatusConvite.Pendente,
        };

        convite.RenovarToken(token, agora, validade);
        return convite;
    }

    public CondicoesDoConvite Condicoes => new(
        Perfil, Funcao, TipoContrato, CustoHora, ProjetoId, HorasPlanejadas, CustoHoraEspecifico, ParceiroExistenteId);

    public bool EstaExpirado(DateTime agora) => Status == StatusConvite.Pendente && agora > DataExpiracao;

    public void Reenviar(string novoToken, DateTime agora, TimeSpan validade)
    {
        if (Status != StatusConvite.Pendente)
            throw new DomainException("Só é possível reenviar convites pendentes.");

        RenovarToken(novoToken, agora, validade);
    }

    public void Cancelar()
    {
        if (Status == StatusConvite.Aceito)
            throw new DomainException("Este convite já foi aceito e não pode ser cancelado.");

        Status = StatusConvite.Cancelado;
    }

    public void GarantirPodeSerAceito(DateTime agora)
    {
        if (Status == StatusConvite.Aceito)
            throw new DomainException("Este convite já foi aceito.");

        if (Status == StatusConvite.Cancelado)
            throw new DomainException("Este convite foi cancelado.");

        if (agora > DataExpiracao)
            throw new DomainException("Este convite expirou. Peça a quem convidou para reenviá-lo.");
    }

    public void Aceitar(Guid usuarioId, Guid parceiroId, DateTime agora)
    {
        GarantirPodeSerAceito(agora);

        if (usuarioId == Guid.Empty || parceiroId == Guid.Empty)
            throw new DomainException("Aceite de convite inválido.");

        UsuarioId = usuarioId;
        ParceiroId = parceiroId;
        Status = StatusConvite.Aceito;
    }

    public static string CalcularHashDoToken(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private void RenovarToken(string token, DateTime agora, TimeSpan validade)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new DomainException("Token de convite inválido.");

        TokenHash = CalcularHashDoToken(token);
        DataEnvio = agora;
        DataExpiracao = agora.Add(validade);
    }

    private static void GarantirCondicoesValidas(CondicoesDoConvite condicoes)
    {
        if (!Enum.IsDefined(condicoes.Perfil) || !Enum.IsDefined(condicoes.Funcao) || !Enum.IsDefined(condicoes.TipoContrato))
            throw new DomainException("Perfil, função ou tipo de contrato do convite inválido.");

        if (condicoes.CustoHora < 0)
            throw new DomainException("Custo hora não pode ser negativo.");

        if (condicoes.ProjetoId == Guid.Empty)
            throw new DomainException("Projeto do convite inválido.");

        if (condicoes.ProjetoId is null)
            return;

        if (condicoes.HorasPlanejadas is null or <= 0)
            throw new DomainException("Informe a quantidade de horas planejadas no projeto.");

        if (condicoes.CustoHoraEspecifico is < 0)
            throw new DomainException("Custo hora específico do projeto não pode ser negativo.");
    }
}
