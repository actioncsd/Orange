using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class CriarProjetoCommandValidator : AbstractValidator<CriarProjetoCommand>
{
    public CriarProjetoCommandValidator()
    {
        RuleFor(x => x.ContaId).NotEmpty().WithMessage("Conta é obrigatória.");
        RuleFor(x => x.CodigoProjeto).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Descricao).MaximumLength(100);
        RuleFor(x => x.GerenteResponsavelId).NotEmpty().WithMessage("Gerente responsável é obrigatório.");
        RuleFor(x => x.TipoProjeto).IsInEnum();
        RuleFor(x => x.CustoComercialPlanejado).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ValorVenda).GreaterThanOrEqualTo(0);
    }
}

public class AtualizarProjetoCommandValidator : AbstractValidator<AtualizarProjetoCommand>
{
    public AtualizarProjetoCommandValidator()
    {
        RuleFor(x => x.CodigoProjeto).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Descricao).MaximumLength(100);
        RuleFor(x => x.GerenteResponsavelId).NotEmpty().WithMessage("Gerente responsável é obrigatório.");
        RuleFor(x => x.TipoProjeto).IsInEnum();
        RuleFor(x => x.CustoComercialPlanejado).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ValorVenda).GreaterThanOrEqualTo(0);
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
