using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class RegistrarMeuApontamentoCommandValidator : AbstractValidator<RegistrarMeuApontamentoCommand>
{
    public RegistrarMeuApontamentoCommandValidator()
    {
        RuleFor(x => x.ProjetoId).NotEmpty().WithMessage("Projeto é obrigatório.");
        RuleFor(x => x.DescricaoAtividade).NotEmpty().MaximumLength(50);
        RuleFor(x => x.HorasAlocadas).GreaterThan(0).WithMessage("Horas alocadas devem ser maiores que zero.")
            .LessThanOrEqualTo(24).WithMessage("Horas alocadas não podem exceder 24 horas em um dia.");
    }
}

public class CriarApontamentoCommandValidator : AbstractValidator<CriarApontamentoCommand>
{
    public CriarApontamentoCommandValidator()
    {
        RuleFor(x => x.ParceiroId).NotEmpty().WithMessage("Parceiro é obrigatório.");
        RuleFor(x => x.ProjetoId).NotEmpty().WithMessage("Projeto é obrigatório.");
        RuleFor(x => x.DescricaoAtividade).NotEmpty().MaximumLength(50);
        RuleFor(x => x.HorasAlocadas).GreaterThan(0).WithMessage("Horas alocadas devem ser maiores que zero.")
            .LessThanOrEqualTo(24).WithMessage("Horas alocadas não podem exceder 24 horas em um dia.");
    }
}
