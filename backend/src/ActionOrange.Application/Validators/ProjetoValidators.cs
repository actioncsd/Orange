using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class CriarProjetoCommandValidator : AbstractValidator<CriarProjetoCommand>
{
    public CriarProjetoCommandValidator()
    {
        RuleFor(x => x.ContaId).NotEmpty().WithMessage("Conta é obrigatória.");
        RuleFor(x => x.CodigoProjeto).CodigoDoProjeto();
        RuleFor(x => x.Nome).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(40);
        RuleFor(x => x.Descricao).MaximumLength(100);
        RuleFor(x => x.TipoDeProjetoId).NotEmpty().WithMessage("Tipo de projeto é obrigatório.");
        RuleFor(x => x.CodigoProposta).MaximumLength(30);
        RuleFor(x => x.Gerentes).NotEmpty().WithMessage("Informe ao menos um gerente.");
        RuleFor(x => x.CustoComercialPlanejado).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.ValorVenda).GreaterThanOrEqualTo(0m);
    }
}

public class AtualizarProjetoCommandValidator : AbstractValidator<AtualizarProjetoCommand>
{
    public AtualizarProjetoCommandValidator()
    {
        RuleFor(x => x.CodigoProjeto).CodigoDoProjeto();
        RuleFor(x => x.Nome).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(40);
        RuleFor(x => x.Descricao).MaximumLength(100);
        RuleFor(x => x.TipoDeProjetoId).NotEmpty().WithMessage("Tipo de projeto é obrigatório.");
        RuleFor(x => x.CodigoProposta).MaximumLength(30);
        RuleFor(x => x.Gerentes).NotEmpty().WithMessage("Informe ao menos um gerente.");
        RuleFor(x => x.CustoComercialPlanejado).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.ValorVenda).GreaterThanOrEqualTo(0m);
    }
}

public class AdicionarNaEquipeCommandValidator : AbstractValidator<AdicionarNaEquipeCommand>
{
    public AdicionarNaEquipeCommandValidator()
    {
        RuleFor(x => x.ParceiroId).NotEmpty().WithMessage("Selecione quem será alocado.");
        RuleFor(x => x.QuantidadeHorasParceiro).GreaterThan(0).WithMessage("Quantidade de horas deve ser maior que zero.");
        RuleFor(x => x.CustoHoraParceiroEspecifico).GreaterThanOrEqualTo(0).When(x => x.CustoHoraParceiroEspecifico is not null);
    }
}

public class AtualizarAlocacaoCommandValidator : AbstractValidator<AtualizarAlocacaoCommand>
{
    public AtualizarAlocacaoCommandValidator()
    {
        RuleFor(x => x.QuantidadeHorasParceiro).GreaterThan(0).WithMessage("Quantidade de horas deve ser maior que zero.");
        RuleFor(x => x.CustoHoraParceiroEspecifico).GreaterThanOrEqualTo(0).When(x => x.CustoHoraParceiroEspecifico is not null);
    }
}
