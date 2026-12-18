import { useEffect, useId, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '../../../../../shared/components/Button/Button';
import { TAMANHO_MAXIMO_NOME_TIPO_PROJETO } from '../../../../../shared/types/Configuracao';
import type { TipoDeProjeto, TipoGerente } from '../../../../../shared/types/Configuracao';
import {
  normalizarSigla, previaDoCodigo, primeiroCampoComErro, validarTipoProjeto,
} from '../../tipoProjetoValidacao';
import type { CampoTipoProjeto, ErrosTipoProjeto } from '../../tipoProjetoValidacao';

export interface DadosTipoProjeto {
  nome: string;
  sigla: string;
  controlaCustoEVenda: boolean;
  gerentes: { tipoGerenteId: string; obrigatorio: boolean }[];
  ativo: boolean;
}

interface TipoProjetoModalProps {
  /** Tipo em edição; sem ele, o modal cadastra um novo. */
  tipo?: TipoDeProjeto | null;
  /** Todos os tipos de gerente da organização (ativos e inativos). */
  tiposGerente: TipoGerente[];
  salvando?: boolean;
  /** Erros por campo devolvidos pelo servidor (ex.: sigla duplicada). */
  errosServidor?: ErrosTipoProjeto;
  onSalvar: (dados: DadosTipoProjeto) => void;
  onCancelar: () => void;
}

export function TipoProjetoModal({ tipo, tiposGerente, salvando = false, errosServidor, onSalvar, onCancelar }: TipoProjetoModalProps) {
  const id = useId();
  const refs = {
    nome: useRef<HTMLInputElement>(null),
    sigla: useRef<HTMLInputElement>(null),
    gerentes: useRef<HTMLDivElement>(null),
  };
  const [nome, setNome] = useState(tipo?.nome ?? '');
  const [sigla, setSigla] = useState(tipo?.sigla ?? '');
  const [controlaCustoEVenda, setControlaCustoEVenda] = useState(tipo?.controlaCustoEVenda ?? false);
  const [ativo, setAtivo] = useState(tipo?.ativo ?? true);
  const [selecionados, setSelecionados] = useState<Record<string, boolean>>(
    () => Object.fromEntries((tipo?.gerentes ?? []).map((g) => [g.tipoGerenteId, g.obrigatorio])),
  );
  const [errosLocais, setErrosLocais] = useState<ErrosTipoProjeto>({});

  const siglaBloqueada = !!tipo?.possuiProjetos;
  const erros: ErrosTipoProjeto = { ...errosServidor, ...errosLocais };
  const vinculados = new Set((tipo?.gerentes ?? []).map((g) => g.tipoGerenteId));
  const semTiposGerente = tiposGerente.length === 0;
  const previa = previaDoCodigo(sigla, tipo);

  function focar(campo: CampoTipoProjeto) {
    if (campo === 'gerentes') refs.gerentes.current?.focus();
    else refs[campo].current?.focus();
  }

  useEffect(() => {
    refs.nome.current?.focus();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    function aoPressionarTecla(evento: KeyboardEvent) {
      if (evento.key === 'Escape' && !salvando) onCancelar();
    }

    document.addEventListener('keydown', aoPressionarTecla);
    return () => document.removeEventListener('keydown', aoPressionarTecla);
  }, [onCancelar, salvando]);

  useEffect(() => {
    if (!errosServidor) return;
    const primeiro = primeiroCampoComErro(errosServidor);
    if (primeiro) focar(primeiro);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [errosServidor]);

  function limparErro(campo: CampoTipoProjeto) {
    setErrosLocais((atuais) => ({ ...atuais, [campo]: undefined }));
  }

  function alternarGerente(tipoGerenteId: string, marcado: boolean) {
    setSelecionados((atuais) => {
      const proximo = { ...atuais };
      if (marcado) proximo[tipoGerenteId] = false;
      else delete proximo[tipoGerenteId];
      return proximo;
    });
    limparErro('gerentes');
  }

  function handleSubmit(evento: FormEvent) {
    evento.preventDefault();
    if (salvando || semTiposGerente) return;

    const gerentes = Object.entries(selecionados).map(([tipoGerenteId, obrigatorio]) => ({ tipoGerenteId, obrigatorio }));
    const invalidos = validarTipoProjeto({ nome, sigla, gerentes }, siglaBloqueada);
    setErrosLocais(invalidos);

    const primeiro = primeiroCampoComErro(invalidos);
    if (primeiro) {
      focar(primeiro);
      return;
    }

    onSalvar({ nome: nome.trim(), sigla: sigla.trim().toUpperCase(), controlaCustoEVenda, gerentes, ativo });
  }

  const idErro = (campo: CampoTipoProjeto) => `${id}-${campo}-erro`;

  return (
    <>
      <div className="modal-backdrop fade show" onClick={salvando ? undefined : onCancelar} />
      <div className="modal fade show d-block" role="dialog" aria-modal="true" aria-labelledby={`${id}-titulo`} style={{ overflowY: 'auto' }}>
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content border-0 shadow" onSubmit={handleSubmit} noValidate>
            <div className="modal-header border-0 pb-0">
              <h5 className="modal-title" id={`${id}-titulo`}>{tipo ? 'Editar tipo de projeto' : 'Novo tipo de projeto'}</h5>
              <button type="button" className="btn-close" aria-label="Fechar" onClick={onCancelar} disabled={salvando} />
            </div>

            <div className="modal-body">
              {semTiposGerente && (
                <div className="alert alert-warning" role="alert">
                  Cadastre um tipo de gerente primeiro.{' '}
                  <Link to="/configuracoes/tipos-gerente" className="alert-link">Ir para Tipos de Gerente</Link>
                </div>
              )}

              <div className="row g-3">
                <div className="col-12 col-sm-8">
                  <label className="form-label" htmlFor={`${id}-nome`}>Nome</label>
                  <input
                    id={`${id}-nome`}
                    ref={refs.nome}
                    className={`form-control ${erros.nome ? 'is-invalid' : ''}`}
                    placeholder="Ex.: Projeto Fechado"
                    value={nome}
                    maxLength={TAMANHO_MAXIMO_NOME_TIPO_PROJETO + 10}
                    onChange={(e) => { setNome(e.target.value); limparErro('nome'); }}
                    aria-invalid={erros.nome ? true : undefined}
                    aria-describedby={erros.nome ? idErro('nome') : undefined}
                  />
                  {erros.nome && <div id={idErro('nome')} className="invalid-feedback d-block">{erros.nome}</div>}
                </div>

                <div className="col-12 col-sm-4">
                  <label className="form-label" htmlFor={`${id}-sigla`}>Sigla (2 a 4 letras)</label>
                  <input
                    id={`${id}-sigla`}
                    ref={refs.sigla}
                    className={`form-control text-uppercase ${erros.sigla ? 'is-invalid' : ''}`}
                    placeholder="PF"
                    value={sigla}
                    maxLength={4}
                    disabled={siglaBloqueada}
                    onChange={(e) => { setSigla(normalizarSigla(e.target.value)); limparErro('sigla'); }}
                    aria-invalid={erros.sigla ? true : undefined}
                    aria-describedby={erros.sigla ? idErro('sigla') : siglaBloqueada ? `${id}-sigla-ajuda` : undefined}
                  />
                  {erros.sigla && <div id={idErro('sigla')} className="invalid-feedback d-block">{erros.sigla}</div>}
                </div>
              </div>

              {siglaBloqueada && (
                <p id={`${id}-sigla-ajuda`} className="form-text mt-1 mb-0">
                  A sigla não pode ser alterada porque já existem projetos deste tipo.
                </p>
              )}

              <fieldset className="mt-3" aria-describedby={erros.gerentes ? idErro('gerentes') : undefined}>
                <legend className="form-label fs-6">Tipos de gerente deste projeto</legend>
                <div ref={refs.gerentes} tabIndex={-1}>
                  {tiposGerente.map((tg) => {
                    const marcado = tg.id in selecionados;
                    const indisponivel = !tg.ativo && !vinculados.has(tg.id);
                    const idCheck = `${id}-gerente-${tg.id}`;

                    return (
                      <div key={tg.id} className="d-flex align-items-center justify-content-between border rounded-2 px-3 py-2 mb-2">
                        <div className="form-check mb-0">
                          <input
                            id={idCheck}
                            className="form-check-input"
                            type="checkbox"
                            checked={marcado}
                            disabled={indisponivel}
                            onChange={(e) => alternarGerente(tg.id, e.target.checked)}
                          />
                          <label className="form-check-label" htmlFor={idCheck}>
                            {tg.nome}
                            {!tg.ativo && <span className="text-muted small ms-2">{indisponivel ? 'inativo, indisponível' : 'inativo'}</span>}
                          </label>
                        </div>

                        {marcado && (
                          <div className="form-check mb-0">
                            <input
                              id={`${idCheck}-obrigatorio`}
                              className="form-check-input"
                              type="checkbox"
                              checked={selecionados[tg.id]}
                              aria-label={`Obrigatório para ${tg.nome}`}
                              onChange={(e) => setSelecionados((atuais) => ({ ...atuais, [tg.id]: e.target.checked }))}
                            />
                            <label className="form-check-label small" htmlFor={`${idCheck}-obrigatorio`}>Obrigatório</label>
                          </div>
                        )}
                      </div>
                    );
                  })}
                </div>
                {erros.gerentes && <div id={idErro('gerentes')} className="invalid-feedback d-block">{erros.gerentes}</div>}
              </fieldset>

              <div className="form-check form-switch mt-3">
                <input
                  id={`${id}-custo`}
                  className="form-check-input"
                  type="checkbox"
                  role="switch"
                  checked={controlaCustoEVenda}
                  onChange={(e) => setControlaCustoEVenda(e.target.checked)}
                />
                <label className="form-check-label" htmlFor={`${id}-custo`}>Controla custo comercial e valor de venda</label>
                <div className="form-text">Ligado: os projetos deste tipo exibem e exigem custo, venda, impostos e margem.</div>
              </div>

              <div className="form-check form-switch mt-3 mb-0">
                <input
                  id={`${id}-ativo`}
                  className="form-check-input"
                  type="checkbox"
                  role="switch"
                  checked={ativo}
                  onChange={(e) => setAtivo(e.target.checked)}
                />
                <label className="form-check-label" htmlFor={`${id}-ativo`}>Ativo</label>
              </div>

              <div className="border border-primary rounded-2 text-primary px-3 py-2 mt-3 small" aria-live="polite">
                Próximo código: <strong>{previa ?? '—'}</strong>
              </div>
            </div>

            <div className="modal-footer border-0 pt-0">
              <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
              <Button type="submit" disabled={salvando || semTiposGerente}>{salvando ? 'Salvando...' : 'Salvar'}</Button>
            </div>
          </form>
        </div>
      </div>
    </>
  );
}
