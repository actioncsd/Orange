import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import type { Parceiro } from '../../../../shared/types/Parceiro';
import type { Projeto } from '../../../../shared/types/Projeto';
import type { ResumoHorasDia } from '../../../../shared/types/Apontamento';
import { hoje } from '../../../../shared/utils/date';

export interface ApontamentoFormValues {
  parceiroId: string;
  dataApontamento: string;
  projetoId: string;
  descricaoAtividade: string;
  horasAlocadas: number;
}

function ConverterHorasDecimal(horas: string): number | null {
  if (!horas) return null;

  const [hora, minuto] = horas.split(':').map(Number);

  if (Number.isNaN(hora) || Number.isNaN(minuto)) return null;

  return Number((hora + minuto / 60).toFixed(2));
}

interface ApontamentoFormProps {
  parceiros: Parceiro[];
  projetos: Projeto[];
  parceiroFixo?: string;
  resumoPreview?: ResumoHorasDia | null;
  salvando?: boolean;
  onSubmit: (values: ApontamentoFormValues) => void;
  onParceiroOuDataChange?: (parceiroId: string, data: string) => void;
}

export function ApontamentoForm({
  parceiros, projetos, parceiroFixo, resumoPreview, salvando = false, onSubmit, onParceiroOuDataChange,
}: ApontamentoFormProps) {
  const [parceiroId, setParceiroId] = useState(parceiroFixo ?? '');
  const [dataApontamento, setDataApontamento] = useState(hoje());
  const [projetoId, setProjetoId] = useState('');
  const [descricaoAtividade, setDescricaoAtividade] = useState('');
  const [horasAlocadas, setHorasAlocadas] = useState('');

  const horasAlocadasDecimal = ConverterHorasDecimal(horasAlocadas);

  function handleParceiroChange(id: string) {
    setParceiroId(id);
    setProjetoId('');
    onParceiroOuDataChange?.(id, dataApontamento);
  }

  function handleDataChange(data: string) {
    setDataApontamento(data);
    onParceiroOuDataChange?.(parceiroFixo ?? parceiroId, data);
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    const parceiro = parceiroFixo ?? parceiroId;
    if (!parceiro || !projetoId || !descricaoAtividade.trim() || !horasAlocadas || horasAlocadasDecimal === null) return;

    onSubmit({
      parceiroId: parceiro,
      dataApontamento,
      projetoId,
      descricaoAtividade: descricaoAtividade.trim(),
      horasAlocadas: horasAlocadasDecimal,
    });

    setDescricaoAtividade('');
    setHorasAlocadas('');
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        {!parceiroFixo && (
          <div>
            <label className="form-label">Consultor</label>
            <select className="form-select" aria-label="Consultor" value={parceiroId} onChange={(e) => handleParceiroChange(e.target.value)} required>
              <option value="">Selecione...</option>
              {parceiros.map((parceiro) => (
                <option key={parceiro.id} value={parceiro.id}>
                  {parceiro.nome}
                </option>
              ))}
            </select>
          </div>
        )}

        <div>
          <label className="form-label">Data</label>
          <input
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
          <label className="form-label">Projeto</label>
          <select className="form-select" aria-label="Projeto" value={projetoId} onChange={(e) => setProjetoId(e.target.value)} required disabled={projetos.length === 0}>
            <option value="">{projetos.length === 0 ? 'Selecione um consultor com vínculo ativo' : 'Selecione...'}</option>
            {projetos.map((projeto) => (
              <option key={projeto.id} value={projeto.id}>
                {projeto.codigoProjeto} - {projeto.nome}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label">Descrição da atividade</label>
          <input
            className="form-control"
            aria-label="Descrição da atividade"
            value={descricaoAtividade}
            onChange={(e) => setDescricaoAtividade(e.target.value)}
            maxLength={50}
            required
          />
        </div>

        <div>
          <label className="form-label">Horas alocadas</label>
          <input
            className="form-control"
            aria-label="Horas alocadas"
            type="time"
            step="900"
            value={horasAlocadas}
            onChange={(e) => setHorasAlocadas(e.target.value)}
            required
          />

          {resumoPreview && !resumoPreview.completo && resumoPreview.mensagem && (
            <div className="form-text text-warning">{resumoPreview.mensagem}</div>
          )}
        </div>

        <div>
          <label className="form-label">Horas em decimal</label>
          <input
            className="form-control"
            aria-label="Horas em decimal"
            type="number"
            step="0.01"
            value={horasAlocadasDecimal ?? ''}
            readOnly
          />
        </div>

      </div>
      <div className="mt-3">
        <Button type="submit" disabled={salvando}>{salvando ? 'Registrando...' : 'Apontar'}</Button>
      </div>
    </form>
  );
}
