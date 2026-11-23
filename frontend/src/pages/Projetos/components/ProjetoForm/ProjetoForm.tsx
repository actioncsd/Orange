import { useEffect, useId, useMemo, useRef, useState } from 'react';
import type { FormEvent, ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '../../../../shared/components/Button/Button';
import type { CreateProjetoInput } from '../../../../shared/services/projetosService';
import type { Conta } from '../../../../shared/types/Conta';
import type { TipoDeProjeto } from '../../../../shared/types/Configuracao';
import type { ProjetoDetalhe } from '../../../../shared/types/Projeto';
import { TAMANHO_MAXIMO, primeiroCampoComErro, validarProjeto } from './projetoValidacao';
import type { CampoProjeto, ErrosProjeto, FormProjeto } from './projetoValidacao';

interface Opcao {
  id: string;
  nome: string;
}

const SUFIXO_NAO_ELEGIVEL = '(atual, inativo ou sem função de gerente)';

interface ProjetoFormProps {
  contas: Conta[];
  /** Membros ativos da organização com função de gerente; o mesmo membro pode ocupar mais de um tipo. */
  gerentes: Opcao[];
  /** Tipos de projeto da organização (ativos e inativos); só os ativos aparecem para escolha. */
  tipos: TipoDeProjeto[];
  /** Projeto em edição (detalhe, com os gerentes); sem ele, o formulário cadastra um novo. */
  projeto?: ProjetoDetalhe;
  salvando?: boolean;
  /** Erros por campo devolvidos pelo servidor (ex.: código duplicado). */
  errosServidor?: ErrosProjeto;
  onSubmit: (values: CreateProjetoInput) => void;
  onCancelar: () => void;
}

function estadoInicial(projeto?: ProjetoDetalhe): FormProjeto {
  return {
    contaId: projeto?.contaId ?? '',
    tipoDeProjetoId: projeto?.tipoDeProjetoId ?? '',
    codigoProjeto: projeto?.codigoProjeto ?? '',
    nome: projeto?.nome ?? '',
    descricao: projeto?.descricao ?? '',
    gerentes: Object.fromEntries((projeto?.gerentes ?? []).map((g) => [g.tipoGerenteId, g.parceiroId])),
    custoComercialPlanejado: projeto?.custoComercialPlanejado != null ? String(projeto.custoComercialPlanejado) : '',
    valorVenda: projeto?.valorVenda != null ? String(projeto.valorVenda) : '',
  };
}

export function ProjetoForm({
  contas, gerentes, tipos, projeto, salvando = false, errosServidor, onSubmit, onCancelar,
}: ProjetoFormProps) {
  const id = useId();
  const ehEdicao = !!projeto;
  const elementos = useRef(new Map<CampoProjeto, HTMLElement>());
  const [form, setForm] = useState<FormProjeto>(() => estadoInicial(projeto));
  const [erros, setErros] = useState<ErrosProjeto>({});
  /** Último código sugerido; enquanto o usuário não editar o campo, ele acompanha a sugestão do tipo. */
  const [sugestao, setSugestao] = useState<string | null>(null);
  const [avisoCodigo, setAvisoCodigo] = useState<string | null>(null);

  // Só os tipos ativos entram em novos projetos; o projeto em edição mantém o seu, mesmo inativo.
  const opcoesDeTipo = useMemo(
    () => tipos.filter((t) => t.ativo || t.id === projeto?.tipoDeProjetoId),
    [tipos, projeto?.tipoDeProjetoId],
  );
  const tipo = opcoesDeTipo.find((t) => t.id === form.tipoDeProjetoId);
  const semTipos = opcoesDeTipo.length === 0;

  const opcoesDeConta = useMemo(() => {
    if (!projeto || contas.some((c) => c.id === projeto.contaId)) return contas.map((c) => ({ id: c.id, nome: c.nome }));
    return [{ id: projeto.contaId, nome: projeto.contaNome }, ...contas.map((c) => ({ id: c.id, nome: c.nome }))];
  }, [contas, projeto]);

  function opcoesDeGerente(tipoGerenteId: string): Opcao[] {
    // O gerente atual continua disponível mesmo que tenha deixado de ser elegível, marcado para não se confundir
    // com um membro elegível de mesmo nome. O servidor aceita mantê-lo, mas não escolhê-lo de novo em outro tipo.
    const atual = projeto?.gerentes.find((g) => g.tipoGerenteId === tipoGerenteId);
    if (!atual || gerentes.some((g) => g.id === atual.parceiroId)) return gerentes;
    return [{ id: atual.parceiroId, nome: `${atual.parceiroNome} ${SUFIXO_NAO_ELEGIVEL}` }, ...gerentes];
  }

  useEffect(() => {
    if (errosServidor) setErros(errosServidor);
  }, [errosServidor]);

  useEffect(() => {
    if (!errosServidor) return;
    const primeiro = primeiroCampoComErro(errosServidor, tipo);
    if (primeiro) elementos.current.get(primeiro)?.focus();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [errosServidor]);

  // Se a lista de tipos for recarregada (ex.: o código sugerido foi tomado por outro cadastro),
  // troca a sugestão pela nova, desde que o usuário não tenha editado o código.
  useEffect(() => {
    if (ehEdicao || !tipo || sugestao === null || tipo.proximoCodigo === sugestao) return;

    if (form.codigoProjeto === sugestao) {
      setForm((atual) => ({ ...atual, codigoProjeto: tipo.proximoCodigo }));
      setAvisoCodigo(`O código ${sugestao} já foi usado. Sugerimos ${tipo.proximoCodigo}.`);
      setErros((atuais) => ({ ...atuais, codigoProjeto: undefined }));
    }
    setSugestao(tipo.proximoCodigo);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [tipo?.proximoCodigo]);

  const registrar = (campo: CampoProjeto) => (elemento: HTMLElement | null) => {
    if (elemento) elementos.current.set(campo, elemento);
    else elementos.current.delete(campo);
  };

  function alterar<K extends keyof FormProjeto>(campo: K, valor: FormProjeto[K]) {
    setForm((atual) => ({ ...atual, [campo]: valor }));
    setErros((atuais) => ({ ...atuais, [campo]: undefined }));
  }

  function escolherTipo(tipoId: string) {
    const novo = opcoesDeTipo.find((t) => t.id === tipoId);
    setErros((atuais) => ({ ...atuais, tipoDeProjetoId: undefined, gerentes: undefined }));
    setAvisoCodigo(null);

    // Na edição, o projeto já salvo mantém o código; no cadastro, o código acompanha a sugestão do tipo.
    const usarSugestao = !ehEdicao && !!novo && (!form.codigoProjeto.trim() || form.codigoProjeto === sugestao);

    setForm((atual) => ({
      ...atual,
      tipoDeProjetoId: tipoId,
      codigoProjeto: usarSugestao && novo ? novo.proximoCodigo : atual.codigoProjeto,
    }));

    if (usarSugestao) setErros((atuais) => ({ ...atuais, codigoProjeto: undefined }));
    if (!ehEdicao) setSugestao(novo?.proximoCodigo ?? null);
  }

  function escolherGerente(tipoGerenteId: string, parceiroId: string) {
    setForm((atual) => ({ ...atual, gerentes: { ...atual.gerentes, [tipoGerenteId]: parceiroId } }));
    setErros((atuais) => ({ ...atuais, [`gerente:${tipoGerenteId}`]: undefined, gerentes: undefined }));
  }

  function handleSubmit(evento: FormEvent) {
    evento.preventDefault();
    if (salvando || semTipos) return;

    const invalidos = validarProjeto(form, tipo);
    setErros(invalidos);

    const primeiro = primeiroCampoComErro(invalidos, tipo);
    if (primeiro || !tipo) {
      if (primeiro) elementos.current.get(primeiro)?.focus();
      return;
    }

    onSubmit({
      contaId: form.contaId,
      codigoProjeto: form.codigoProjeto.trim(),
      nome: form.nome.trim(),
      descricao: form.descricao.trim(),
      tipoDeProjetoId: tipo.id,
      codigoProposta: projeto?.codigoProposta ?? null,
      custoComercialPlanejado: tipo.controlaCustoEVenda ? Number(form.custoComercialPlanejado) : null,
      valorVenda: tipo.controlaCustoEVenda ? Number(form.valorVenda) : null,
      gerentes: tipo.gerentes
        .filter((g) => form.gerentes[g.tipoGerenteId])
        .map((g) => ({ tipoGerenteId: g.tipoGerenteId, parceiroId: form.gerentes[g.tipoGerenteId] })),
    });
  }

  const idDe = (campo: CampoProjeto) => `${id}-${campo.replace(':', '-')}`;

  /** Rótulo, controle e erro de um campo, com os atributos de acessibilidade ligados ao erro. */
  function campo(nome: CampoProjeto, rotulo: string, controle: (props: CampoProps) => ReactNode, ajuda?: ReactNode) {
    const erro = erros[nome];
    const idErro = `${idDe(nome)}-erro`;
    const idAjuda = `${idDe(nome)}-ajuda`;
    const descritores = [erro ? idErro : null, ajuda ? idAjuda : null].filter(Boolean).join(' ') || undefined;

    return (
      <div>
        <label className="form-label" htmlFor={idDe(nome)}>{rotulo}</label>
        {controle({
          id: idDe(nome),
          ref: registrar(nome),
          'aria-invalid': erro ? true : undefined,
          'aria-describedby': descritores,
          invalida: !!erro,
        })}
        {ajuda && <div id={idAjuda} className="form-text">{ajuda}</div>}
        {erro && <div id={idErro} className="invalid-feedback d-block">{erro}</div>}
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      {semTipos && (
        <div className="alert alert-warning" role="alert">
          Cadastre ao menos um Tipo de Projeto em{' '}
          <Link to="/configuracoes/tipos-projeto" className="alert-link">Configurações</Link>.
        </div>
      )}

      <div className="row row-cols-1 row-cols-md-2 g-3">
        {campo('contaId', 'Conta', (p) => (
          <select
            id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
            className={`form-select ${p.invalida ? 'is-invalid' : ''}`}
            value={form.contaId}
            onChange={(e) => alterar('contaId', e.target.value)}
            disabled={ehEdicao}
          >
            <option value="">Selecione...</option>
            {opcoesDeConta.map((conta) => <option key={conta.id} value={conta.id}>{conta.nome}</option>)}
          </select>
        ))}

        {campo('tipoDeProjetoId', 'Tipo de Projeto', (p) => (
          <select
            id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
            className={`form-select ${p.invalida ? 'is-invalid' : ''}`}
            value={form.tipoDeProjetoId}
            onChange={(e) => escolherTipo(e.target.value)}
            disabled={semTipos}
          >
            <option value="">Selecione...</option>
            {opcoesDeTipo.map((t) => (
              <option key={t.id} value={t.id}>{t.ativo ? t.nome : `${t.nome} (inativo)`}</option>
            ))}
          </select>
        ))}

        {campo('codigoProjeto', 'Código do Projeto', (p) => (
          <input
            id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
            className={`form-control ${p.invalida ? 'is-invalid' : ''}`}
            value={form.codigoProjeto}
            maxLength={TAMANHO_MAXIMO.codigoProjeto}
            onChange={(e) => { alterar('codigoProjeto', e.target.value); setAvisoCodigo(null); }}
          />
        ), avisoCodigo ?? (!ehEdicao && tipo ? 'Sugerido pelo tipo. Você pode editar.' : undefined))}

        {campo('nome', 'Nome do Projeto', (p) => (
          <input
            id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
            className={`form-control ${p.invalida ? 'is-invalid' : ''}`}
            value={form.nome}
            maxLength={TAMANHO_MAXIMO.nome}
            onChange={(e) => alterar('nome', e.target.value)}
          />
        ))}

        {campo('descricao', 'Descrição', (p) => (
          <input
            id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
            className={`form-control ${p.invalida ? 'is-invalid' : ''}`}
            value={form.descricao}
            maxLength={TAMANHO_MAXIMO.descricao}
            onChange={(e) => alterar('descricao', e.target.value)}
          />
        ))}
      </div>

      {tipo && (
        <fieldset className="mt-3">
          <legend className="form-label fs-6 mb-2">Gerentes (um por tipo do projeto)</legend>
          <div className="row row-cols-1 row-cols-md-2 g-3" ref={registrar('gerentes')} tabIndex={-1}>
            {tipo.gerentes.map((g) => (
              <div key={g.tipoGerenteId}>
                {campo(
                  `gerente:${g.tipoGerenteId}`,
                  g.obrigatorio ? `${g.tipoGerenteNome} *` : g.tipoGerenteNome,
                  (p) => (
                    <select
                      id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
                      className={`form-select ${p.invalida ? 'is-invalid' : ''}`}
                      value={form.gerentes[g.tipoGerenteId] ?? ''}
                      onChange={(e) => escolherGerente(g.tipoGerenteId, e.target.value)}
                    >
                      <option value="">{g.obrigatorio ? 'Selecione...' : 'Nenhum'}</option>
                      {opcoesDeGerente(g.tipoGerenteId).map((membro) => <option key={membro.id} value={membro.id}>{membro.nome}</option>)}
                    </select>
                  ),
                )}
              </div>
            ))}
          </div>
          {tipo.gerentes.some((g) => g.obrigatorio) && <p className="form-text mb-0 mt-1">* gerente obrigatório</p>}
          {erros.gerentes && <div className="invalid-feedback d-block" role="alert">{erros.gerentes}</div>}
          {gerentes.length === 0 && (
            <p className="form-text mb-0 mt-1">
              Nenhum membro ativo com função de gerente. Defina a função em <Link to="/equipe">Equipe</Link>.
            </p>
          )}
        </fieldset>
      )}

      {tipo?.controlaCustoEVenda && (
        <div className="row row-cols-1 row-cols-md-2 g-3 mt-0">
          {campo('custoComercialPlanejado', 'Custo Comercial Planejado', (p) => (
            <input
              id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
              className={`form-control ${p.invalida ? 'is-invalid' : ''}`}
              type="number" min="0" step="0.01"
              value={form.custoComercialPlanejado}
              onChange={(e) => alterar('custoComercialPlanejado', e.target.value)}
            />
          ))}

          {campo('valorVenda', 'Valor de Venda', (p) => (
            <input
              id={p.id} ref={p.ref} aria-invalid={p['aria-invalid']} aria-describedby={p['aria-describedby']}
              className={`form-control ${p.invalida ? 'is-invalid' : ''}`}
              type="number" min="0" step="0.01"
              value={form.valorVenda}
              onChange={(e) => alterar('valorVenda', e.target.value)}
            />
          ))}
        </div>
      )}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando || semTipos}>
          {salvando ? 'Salvando...' : ehEdicao ? 'Salvar alterações' : 'Cadastrar Projeto'}
        </Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}

interface CampoProps {
  id: string;
  ref: (elemento: HTMLElement | null) => void;
  'aria-invalid': true | undefined;
  'aria-describedby': string | undefined;
  invalida: boolean;
}
