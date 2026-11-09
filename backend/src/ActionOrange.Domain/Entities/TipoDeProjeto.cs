using System.Text.RegularExpressions;
using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class TipoDeProjeto : ITenantEntity
{
    public const int TamanhoMaximoNome = 40;
    public const int DigitosDaSequencia = 5;

    private readonly List<TipoDeProjetoGerente> _gerentes = [];

    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string Sigla { get; private set; } = string.Empty;
    public bool ControlaCustoEVenda { get; private set; }
    public int UltimoNumero { get; private set; }
    public bool Ativo { get; private set; }
    public IReadOnlyCollection<TipoDeProjetoGerente> Gerentes => _gerentes;

    private TipoDeProjeto() { }

    private TipoDeProjeto(Guid id, Guid organizacaoId, string nome, string sigla, bool controlaCustoEVenda, int ultimoNumero, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        Nome = nome;
        Sigla = sigla;
        ControlaCustoEVenda = controlaCustoEVenda;
        UltimoNumero = ultimoNumero;
        Ativo = ativo;
    }

    public static TipoDeProjeto Create(
        Guid organizacaoId, string nome, string sigla, bool controlaCustoEVenda, IEnumerable<(Guid TipoGerenteId, bool Obrigatorio)> gerentes)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O tipo de projeto deve estar vinculado a uma organização.");

        var tipo = new TipoDeProjeto(Guid.NewGuid(), organizacaoId, NomeValido(nome), SiglaValida(sigla), controlaCustoEVenda, 0, ativo: true);
        tipo.DefinirGerentes(gerentes);
        return tipo;
    }

    public static TipoDeProjeto Restore(
        Guid id, Guid organizacaoId, string nome, string sigla, bool controlaCustoEVenda, int ultimoNumero, bool ativo)
        => new(id, organizacaoId, nome, sigla, controlaCustoEVenda, ultimoNumero, ativo);

    public void Atualizar(string nome, string sigla, bool controlaCustoEVenda, bool possuiProjetos, IEnumerable<(Guid TipoGerenteId, bool Obrigatorio)> gerentes)
    {
        var novaSigla = SiglaValida(sigla);

        if (possuiProjetos && !string.Equals(novaSigla, Sigla, StringComparison.Ordinal))
            throw new CampoInvalidoException("Sigla", "A sigla não pode ser alterada porque já existem projetos deste tipo.");

        Nome = NomeValido(nome);
        Sigla = novaSigla;
        ControlaCustoEVenda = controlaCustoEVenda;
        DefinirGerentes(gerentes);
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    public string FormatarCodigo(int numero) => $"{Sigla}{numero.ToString().PadLeft(DigitosDaSequencia, '0')}";

    public bool TentarObterNumero(string codigo, out int numero)
    {
        numero = 0;

        if (string.IsNullOrEmpty(codigo) || !codigo.StartsWith(Sigla, StringComparison.Ordinal))
            return false;

        var sufixo = codigo[Sigla.Length..];

        return sufixo.Length == DigitosDaSequencia && sufixo.All(char.IsAsciiDigit) && int.TryParse(sufixo, out numero);
    }

    public void RegistrarCodigoUsado(string codigo)
    {
        if (TentarObterNumero(codigo, out var numero) && numero > UltimoNumero)
            UltimoNumero = numero;
    }

    public bool ExigeTipoDeGerente(Guid tipoGerenteId) => _gerentes.Any(g => g.TipoGerenteId == tipoGerenteId);

    private void DefinirGerentes(IEnumerable<(Guid TipoGerenteId, bool Obrigatorio)> gerentes)
    {
        var lista = gerentes.ToList();

        if (lista.Count == 0)
            throw new CampoInvalidoException("Gerentes", "Selecione ao menos um tipo de gerente.");

        if (lista.Any(g => g.TipoGerenteId == Guid.Empty) || lista.Select(g => g.TipoGerenteId).Distinct().Count() != lista.Count)
            throw new CampoInvalidoException("Gerentes", "Tipos de gerente inválidos ou repetidos.");

        _gerentes.RemoveAll(existente => lista.All(g => g.TipoGerenteId != existente.TipoGerenteId));

        foreach (var (tipoGerenteId, obrigatorio) in lista)
        {
            var existente = _gerentes.FirstOrDefault(g => g.TipoGerenteId == tipoGerenteId);

            if (existente is null)
                _gerentes.Add(TipoDeProjetoGerente.Create(Id, tipoGerenteId, obrigatorio));
            else
                existente.DefinirObrigatorio(obrigatorio);
        }
    }

    private static string NomeValido(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new CampoInvalidoException("Nome", "Nome é obrigatório.");

        var valor = nome.Trim();

        if (valor.Length > TamanhoMaximoNome)
            throw new CampoInvalidoException("Nome", $"Nome deve ter no máximo {TamanhoMaximoNome} caracteres.");

        return valor;
    }

    private static string SiglaValida(string sigla)
    {
        var valor = (sigla ?? string.Empty).Trim().ToUpperInvariant();

        if (!Regex.IsMatch(valor, "^[A-Z]{2,4}$"))
            throw new CampoInvalidoException("Sigla", "Sigla deve ter de 2 a 4 letras.");

        return valor;
    }
}

public class TipoDeProjetoGerente
{
    public Guid TipoDeProjetoId { get; private set; }
    public Guid TipoGerenteId { get; private set; }
    public bool Obrigatorio { get; private set; }

    private TipoDeProjetoGerente() { }

    private TipoDeProjetoGerente(Guid tipoDeProjetoId, Guid tipoGerenteId, bool obrigatorio)
    {
        TipoDeProjetoId = tipoDeProjetoId;
        TipoGerenteId = tipoGerenteId;
        Obrigatorio = obrigatorio;
    }

    public static TipoDeProjetoGerente Create(Guid tipoDeProjetoId, Guid tipoGerenteId, bool obrigatorio)
        => new(tipoDeProjetoId, tipoGerenteId, obrigatorio);

    public void DefinirObrigatorio(bool obrigatorio) => Obrigatorio = obrigatorio;
}
