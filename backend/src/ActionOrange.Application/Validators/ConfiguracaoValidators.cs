using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class CriarTipoGerenteCommandValidator : AbstractValidator<CriarTipoGerenteCommand>
{
    public CriarTipoGerenteCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(40);
    }
}

public class AtualizarTipoGerenteCommandValidator : AbstractValidator<AtualizarTipoGerenteCommand>
{
    public AtualizarTipoGerenteCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(40);
    }
}

public class CriarTipoDeProjetoCommandValidator : AbstractValidator<CriarTipoDeProjetoCommand>
{
    public CriarTipoDeProjetoCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(40);
        RuleFor(x => x.Sigla).SiglaDoTipo();
        RuleFor(x => x.Gerentes).NotEmpty().WithMessage("Selecione ao menos um tipo de gerente.");
    }
}

public class AtualizarTipoDeProjetoCommandValidator : AbstractValidator<AtualizarTipoDeProjetoCommand>
{
    public AtualizarTipoDeProjetoCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(40);
        RuleFor(x => x.Sigla).SiglaDoTipo();
        RuleFor(x => x.Gerentes).NotEmpty().WithMessage("Selecione ao menos um tipo de gerente.");
    }
}
