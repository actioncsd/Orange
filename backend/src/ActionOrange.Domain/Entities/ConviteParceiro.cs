using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

public class ConviteParceiro : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid ProjetoId { get; private set; }
    public Email Email { get; private set; } = null!;
    public string Token { get; private set; } = string.Empty;
    public StatusConvite Status { get; private set; }
    public DateTime DataEnvio { get; private set; }
    public DateTime DataExpiracao { get; private set; }
    public Guid? ParceiroId { get; private set; }

    private ConviteParceiro() { }

    private ConviteParceiro(
        Guid id, Guid organizacaoId, Guid projetoId, Email email, string token,
        StatusConvite status, DateTime dataEnvio, DateTime dataExpiracao, Guid? parceiroId)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ProjetoId = projetoId;
        Email = email;
        Token = token;
        Status = status;
        DataEnvio = dataEnvio;
        DataExpiracao = dataExpiracao;
        ParceiroId = parceiroId;
    }

    public static ConviteParceiro Create(Guid organizacaoId, Guid projetoId, string email, string token, DateTime agora, TimeSpan validade)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O convite deve estar vinculado a uma organização.");

        if (projetoId == Guid.Empty)
            throw new DomainException("O convite deve estar vinculado a um projeto.");

        if (string.IsNullOrWhiteSpace(token))
            throw new DomainException("Token de convite inválido.");

        return new ConviteParceiro(
            Guid.NewGuid(), organizacaoId, projetoId, Email.Create(email), token,
            StatusConvite.Pendente, agora, agora.Add(validade), parceiroId: null);
    }

    public static ConviteParceiro Restore(
        Guid id, Guid organizacaoId, Guid projetoId, Email email, string token,
        StatusConvite status, DateTime dataEnvio, DateTime dataExpiracao, Guid? parceiroId)
        => new(id, organizacaoId, projetoId, email, token, status, dataEnvio, dataExpiracao, parceiroId);

    public void Reenviar(string novoToken, DateTime agora, TimeSpan validade)
    {
        if (Status == StatusConvite.CadastroConcluido)
            throw new DomainException("Este convite já foi concluído e não pode ser reenviado.");

        if (string.IsNullOrWhiteSpace(novoToken))
            throw new DomainException("Token de convite inválido.");

        Token = novoToken;
        DataEnvio = agora;
        DataExpiracao = agora.Add(validade);
    }

    public void GarantirElegivelParaCadastro(string token, DateTime agora)
    {
        if (Status == StatusConvite.CadastroConcluido)
            throw new DomainException("Este convite já foi utilizado para concluir um cadastro.");

        if (Token != token)
            throw new DomainException("Token de convite inválido.");

        if (agora > DataExpiracao)
            throw new DomainException("Este convite expirou. Solicite ao administrador o reenvio do convite.");
    }

    public void ConcluirCadastro(Guid parceiroId)
    {
        ParceiroId = parceiroId;
        Status = StatusConvite.CadastroConcluido;
    }
}
