using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class AtualizarMembroCommandValidator : AbstractValidator<AtualizarMembroCommand>
{
    public AtualizarMembroCommandValidator()
    {
        RuleFor(x => x.Perfil).IsInEnum();
        RuleFor(x => x.Funcao).IsInEnum();
        RuleFor(x => x.TipoContrato).IsInEnum();
        RuleFor(x => x.CustoHora).GreaterThanOrEqualTo(0).WithMessage("Custo hora não pode ser negativo.");
    }
}
