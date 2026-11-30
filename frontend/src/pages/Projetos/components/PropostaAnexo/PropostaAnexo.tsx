import { useId, useRef, useState } from 'react';
import type { DragEvent } from 'react';
import { formatarTamanhoDeArquivo } from '../../../../shared/utils/formatters';
import { EXTENSOES_DA_PROPOSTA } from './propostaArquivo';

export interface ArquivoExibido {
  nome: string;
  tamanho: number;
}

interface PropostaAnexoProps {
  /** Arquivo mostrado no bloco: o escolhido agora ou o já salvo no projeto. */
  arquivo: ArquivoExibido | null;
  /** O arquivo mostrado ainda não foi enviado; vai junto ao salvar o projeto. */
  pendente?: boolean;
  /** O arquivo salvo será removido ao salvar o projeto. */
  remocaoPendente?: boolean;
  erro?: string;
  /** Percentual do envio em andamento (0 a 100); null quando não há envio. */
  progresso?: number | null;
  baixando?: boolean;
  desabilitado?: boolean;
  /** Recebe o botão de escolher arquivo, para o formulário levar o foco até ele quando houver erro. */
  refEscolher?: (elemento: HTMLElement | null) => void;
  onSelecionar: (arquivo: File) => void;
  onRemover: () => void;
  onBaixar: () => void;
}

/** Área "Arraste o arquivo ou escolha" com o arquivo atual e as ações Baixar, Substituir e Remover. */
export function PropostaAnexo({
  arquivo, pendente = false, remocaoPendente = false, erro, progresso = null, baixando = false, desabilitado = false,
  refEscolher, onSelecionar, onRemover, onBaixar,
}: PropostaAnexoProps) {
  const id = useId();
  const entrada = useRef<HTMLInputElement>(null);
  const [arrastando, setArrastando] = useState(false);
  const idErro = `${id}-erro`;
  const idAjuda = `${id}-ajuda`;

  const escolher = () => entrada.current?.click();

  function soltar(evento: DragEvent<HTMLDivElement>) {
    evento.preventDefault();
    setArrastando(false);
    if (desabilitado) return;

    const solto = evento.dataTransfer.files?.[0];
    if (solto) onSelecionar(solto);
  }

  return (
    <div>
      <label className="visually-hidden" htmlFor={`${id}-arquivo`}>Arquivo da proposta</label>
      <input
        ref={entrada}
        id={`${id}-arquivo`}
        type="file"
        className="visually-hidden"
        tabIndex={-1}
        accept={EXTENSOES_DA_PROPOSTA.join(',')}
        aria-invalid={erro ? true : undefined}
        aria-describedby={erro ? `${idAjuda} ${idErro}` : idAjuda}
        disabled={desabilitado}
        onChange={(evento) => {
          const escolhido = evento.target.files?.[0];
          // Limpa o valor para que escolher o mesmo arquivo de novo dispare a troca.
          evento.target.value = '';
          if (escolhido) onSelecionar(escolhido);
        }}
      />

      <div
        className={`rounded p-3 text-center small ${arrastando ? 'bg-body-tertiary' : ''}`}
        style={{ border: `1px dashed var(${erro ? '--bs-danger' : arrastando ? '--bs-primary' : '--bs-border-color'})` }}
        onDragOver={(evento) => {
          evento.preventDefault();
          if (!desabilitado) setArrastando(true);
        }}
        onDragLeave={() => setArrastando(false)}
        onDrop={soltar}
      >
        Arraste o arquivo ou{' '}
        <button
          type="button"
          ref={refEscolher}
          className="btn btn-link btn-sm p-0 align-baseline"
          onClick={escolher}
          disabled={desabilitado}
          aria-describedby={idAjuda}
        >
          escolha
        </button>
        <div id={idAjuda} className="text-body-secondary">PDF, DOC, DOCX, XLS, XLSX · até 10 MB</div>
      </div>

      {arquivo && (
        <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 border rounded px-3 py-2 mt-2 small">
          <span>
            {arquivo.nome} · {formatarTamanhoDeArquivo(arquivo.tamanho)}
            {pendente && <span className="text-body-secondary"> · será enviado ao salvar</span>}
          </span>
          <span className="d-flex flex-wrap gap-2">
            <button
              type="button" className="btn btn-outline-secondary btn-sm" onClick={onBaixar}
              disabled={desabilitado || baixando} aria-label={`Baixar ${arquivo.nome}`}
            >
              {baixando ? 'Baixando...' : 'Baixar'}
            </button>
            <button
              type="button" className="btn btn-outline-secondary btn-sm" onClick={escolher}
              disabled={desabilitado} aria-label={`Substituir ${arquivo.nome}`}
            >
              Substituir
            </button>
            <button
              type="button" className="btn btn-outline-danger btn-sm" onClick={onRemover}
              disabled={desabilitado} aria-label={`Remover ${arquivo.nome}`}
            >
              Remover
            </button>
          </span>
        </div>
      )}

      {remocaoPendente && !arquivo && (
        <p className="form-text mb-0 mt-2">O arquivo atual será removido ao salvar.</p>
      )}

      {progresso !== null && (
        <div
          className="progress mt-2" role="progressbar" aria-label="Envio da proposta"
          aria-valuenow={progresso} aria-valuemin={0} aria-valuemax={100}
        >
          <div className="progress-bar" style={{ width: `${progresso}%` }}>{progresso}%</div>
        </div>
      )}

      {erro && <div id={idErro} className="invalid-feedback d-block">{erro}</div>}
    </div>
  );
}
