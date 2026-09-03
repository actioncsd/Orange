using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class EnviarConviteParceiroCommandValidator : AbstractValidator<EnviarConviteParceiroCommand>
{
    public EnviarConviteParceiroCommandValidator()
    {
        RuleFor(x => x.ProjetoId).NotEmpty().WithMessage("Projeto é obrigatório.");
        RuleFor(x => x.Email).Email();
    }
}

public class AceitarConviteParceiroCommandValidator : AbstractValidator<AceitarConviteParceiroCommand>
{
    public AceitarConviteParceiroCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("Token de convite é obrigatório.");
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Cpf).Cpf();
        RuleFor(x => x.TipoContrato).IsInEnum();
        RuleFor(x => x.Funcao).IsInEnum();
        RuleFor(x => x.CustoHora).GreaterThanOrEqualTo(0).WithMessage("Custo hora não pode ser negativo.");
        RuleFor(x => x.Senha).Senha();
        RuleFor(x => x.ConfirmarSenha).NotEmpty().WithMessage("Confirmação de senha é obrigatória.")
            .Equal(x => x.Senha).WithMessage("As senhas informadas não coincidem.");
    }
}
