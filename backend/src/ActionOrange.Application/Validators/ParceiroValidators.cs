using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class CriarParceiroCommandValidator : AbstractValidator<CriarParceiroCommand>
{
    public CriarParceiroCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Cpf).Cpf();
        RuleFor(x => x.TipoContrato).IsInEnum();
        RuleFor(x => x.Funcao).IsInEnum();
        RuleFor(x => x.CustoHora).GreaterThanOrEqualTo(0).WithMessage("Custo hora não pode ser negativo.");
    }
}

public class AtualizarParceiroCommandValidator : AbstractValidator<AtualizarParceiroCommand>
{
    public AtualizarParceiroCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(40);
        RuleFor(x => x.TipoContrato).IsInEnum();
        RuleFor(x => x.Funcao).IsInEnum();
        RuleFor(x => x.CustoHora).GreaterThanOrEqualTo(0).WithMessage("Custo hora não pode ser negativo.");
    }
}
