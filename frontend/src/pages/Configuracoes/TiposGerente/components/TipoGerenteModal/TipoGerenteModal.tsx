import { useEffect, useId, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../../shared/components/Button/Button';
import { validarNomeTipoGerente } from '../../tipoGerenteValidacao';
import { TAMANHO_MAXIMO_NOME_TIPO_GERENTE } from '../../../../../shared/types/Configuracao';
import type { TipoGerente } from '../../../../../shared/types/Configuracao';

export interface DadosTipoGerente {
  nome: string;
  ativo: boolean;
}

interface TipoGerenteModalProps {
  /** Tipo em edição; sem ele, o modal cadastra um novo. */
  tipo?: TipoGerente | null;
  salvando?: boolean;
  /** Erro do servidor associado ao campo nome (ex.: nome duplicado). */
  erroNome?: string;
  onSalvar: (dados: DadosTipoGerente) => void;
  onCancelar: () => void;
}

export function TipoGerenteModal({ tipo, salvando = false, erroNome, onSalvar, onCancelar }: TipoGerenteModalProps) {
  const idTitulo = useId();
  const idCampo = useId();
  const idErro = `${idCampo}-erro`;
  const campoRef = useRef<HTMLInputElement>(null);
  const [nome, setNome] = useState(tipo?.nome ?? '');
  const [ativo, setAtivo] = useState(tipo?.ativo ?? true);
  const [erroLocal, setErroLocal] = useState<string | null>(null);

  const erro = erroLocal ?? erroNome;

  useEffect(() => {
    campoRef.current?.focus();
  }, []);

  useEffect(() => {
    function aoPressionarTecla(evento: KeyboardEvent) {
      if (evento.key === 'Escape' && !salvando) onCancelar();
    }

    document.addEventListener('keydown', aoPressionarTecla);
    return () => document.removeEventListener('keydown', aoPressionarTecla);
  }, [onCancelar, salvando]);

  useEffect(() => {
    if (erroNome) campoRef.current?.focus();
  }, [erroNome]);

  function handleSubmit(evento: FormEvent) {
    evento.preventDefault();
    if (salvando) return;

    const invalido = validarNomeTipoGerente(nome);
    setErroLocal(invalido);

    if (invalido) {
      campoRef.current?.focus();
      return;
    }

    onSalvar({ nome: nome.trim(), ativo });
  }

  return (
    <>
      <div className="modal-backdrop fade show" onClick={salvando ? undefined : onCancelar} />
      <div className="modal fade show d-block" role="dialog" aria-modal="true" aria-labelledby={idTitulo}>
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content border-0 shadow" onSubmit={handleSubmit} noValidate>
            <div className="modal-header border-0 pb-0">
              <h5 className="modal-title" id={idTitulo}>{tipo ? 'Editar tipo de gerente' : 'Novo tipo de gerente'}</h5>
              <button type="button" className="btn-close" aria-label="Fechar" onClick={onCancelar} disabled={salvando} />
            </div>

            <div className="modal-body">
              <label className="form-label" htmlFor={idCampo}>Nome</label>
              <input
                id={idCampo}
                ref={campoRef}
                className={`form-control ${erro ? 'is-invalid' : ''}`}
                placeholder="Ex.: Gerente Técnico"
                value={nome}
                onChange={(e) => { setNome(e.target.value); setErroLocal(null); }}
                maxLength={TAMANHO_MAXIMO_NOME_TIPO_GERENTE + 10}
                aria-invalid={erro ? true : undefined}
                aria-describedby={erro ? idErro : undefined}
              />
              {erro && <div id={idErro} className="invalid-feedback d-block">{erro}</div>}

              <div className="form-check form-switch mt-3 mb-0">
                <input
                  id={`${idCampo}-ativo`}
                  className="form-check-input"
                  type="checkbox"
                  role="switch"
                  checked={ativo}
                  onChange={(e) => setAtivo(e.target.checked)}
                />
                <label className="form-check-label" htmlFor={`${idCampo}-ativo`}>Ativo</label>
              </div>
            </div>

            <div className="modal-footer border-0 pt-0">
              <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
              <Button type="submit" disabled={salvando}>{salvando ? 'Salvando...' : 'Salvar'}</Button>
            </div>
          </form>
        </div>
      </div>
    </>
  );
}
