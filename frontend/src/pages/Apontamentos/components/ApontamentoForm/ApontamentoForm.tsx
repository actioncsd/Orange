import { useMemo, useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import type { MeuProjeto, RegistrarApontamentoInput, ResumoDiaOrganizacao } from '../../../../shared/types/MinhaArea';
import { hoje } from '../../../../shared/utils/date';

export type ApontamentoFormValues = RegistrarApontamentoInput;

function converterHorasDecimal(horas: string): number | null {
  if (!horas) return null;

  const [hora, minuto] = horas.split(':').map(Number);

  if (Number.isNaN(hora) || Number.isNaN(minuto)) return null;

  return Number((hora + minuto / 60).toFixed(2));
}

interface ApontamentoFormProps {
  /** Projetos em que o usuário está alocado, de todas as organizações. */
  projetos: MeuProjeto[];
  /** Resumo da data escolhida, por organização (para avisar sobre a carga horária do contrato). */
  resumosDaData?: ResumoDiaOrganizacao[];
  salvando?: boolean;
  onSubmit: (values: ApontamentoFormValues) => void;
  onDataChange?: (data: string) => void;
}

export function ApontamentoForm({ projetos, resumosDaData = [], salvando = false, onSubmit, onDataChange }: ApontamentoFormProps) {
  const [dataApontamento, setDataApontamento] = useState(hoje());
  const [projetoId, setProjetoId] = useState('');
  const [descricaoAtividade, setDescricaoAtividade] = useState('');
  const [horasAlocadas, setHorasAlocadas] = useState('');

  const horasAlocadasDecimal = converterHorasDecimal(horasAlocadas);
  const projetosQueApontam = useMemo(() => projetos.filter((projeto) => projeto.podeApontar), [projetos]);

  const projetosPorOrganizacao = useMemo(() => {
    const grupos = new Map<string, MeuProjeto[]>();
    for (const projeto of projetosQueApontam) {
      grupos.set(projeto.organizacaoNome, [...(grupos.get(projeto.organizacaoNome) ?? []), projeto]);
    }
    return [...grupos.entries()];
  }, [projetosQueApontam]);

  const organizacaoDoProjeto = projetosQueApontam.find((projeto) => projeto.projetoId === projetoId)?.organizacaoId;
  const resumoDaOrganizacao = resumosDaData.find((resumo) => resumo.organizacaoId === organizacaoDoProjeto);

  function handleDataChange(data: string) {
    setDataApontamento(data);
    onDataChange?.(data);
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!projetoId || !descricaoAtividade.trim() || !horasAlocadas || horasAlocadasDecimal === null) return;

    onSubmit({
      projetoId,
      dataApontamento,
      descricaoAtividade: descricaoAtividade.trim(),
      horasAlocadas: horasAlocadasDecimal,
    });

    setDescricaoAtividade('');
    setHorasAlocadas('');
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        <div>
          <label className="form-label" htmlFor="apontamento-projeto">Projeto</label>
          <select
            id="apontamento-projeto"
            className="form-select"
            aria-label="Projeto"
            value={projetoId}
            onChange={(e) => setProjetoId(e.target.value)}
            required
            disabled={projetosQueApontam.length === 0}
          >
            <option value="">{projetosQueApontam.length === 0 ? 'Nenhum projeto disponível' : 'Selecione...'}</option>
            {projetosPorOrganizacao.map(([organizacao, projetosDaOrganizacao]) => (
              <optgroup key={organizacao} label={organizacao}>
                {projetosDaOrganizacao.map((projeto) => (
                  <option key={projeto.projetoId} value={projeto.projetoId}>
                    {projeto.codigoProjeto} - {projeto.projetoNome}
                  </option>
                ))}
              </optgroup>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="apontamento-data">Data</label>
          <input
            id="apontamento-data"
            className="form-control"
            aria-label="Data do apontamento"
            type="date"
            value={dataApontamento}
            max={hoje()}
            onChange={(e) => handleDataChange(e.target.value)}
            required
          />
        </div>

        <div>
          <label className="form-label" htmlFor="apontamento-descricao">Descrição da atividade</label>
          <input
            id="apontamento-descricao"
            className="form-control"
            aria-label="Descrição da atividade"
            value={descricaoAtividade}
            onChange={(e) => setDescricaoAtividade(e.target.value)}
            maxLength={50}
            required
          />
        </div>

        <div>
          <label className="form-label" htmlFor="apontamento-horas">Horas alocadas</label>
          <input
            id="apontamento-horas"
            className="form-control"
            aria-label="Horas alocadas"
            type="time"
            step="900"
            value={horasAlocadas}
            onChange={(e) => setHorasAlocadas(e.target.value)}
            required
          />

          {resumoDaOrganizacao && !resumoDaOrganizacao.completo && resumoDaOrganizacao.mensagem && (
            <div className="form-text text-warning">
              {resumoDaOrganizacao.organizacaoNome}: {resumoDaOrganizacao.mensagem}
            </div>
          )}
        </div>

        <div>
          <label className="form-label" htmlFor="apontamento-decimal">Horas em decimal</label>
          <input
            id="apontamento-decimal"
            className="form-control"
            aria-label="Horas em decimal"
            type="number"
            step="0.01"
            value={horasAlocadasDecimal ?? ''}
            disabled
          />
        </div>
      </div>
      <div className="mt-3">
        <Button type="submit" disabled={salvando || projetosQueApontam.length === 0}>{salvando ? 'Registrando...' : 'Apontar'}</Button>
      </div>
    </form>
  );
}
