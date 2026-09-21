import type { ResumoHorasDia as ResumoHorasDiaType } from '../../../../shared/types/Apontamento';

interface ResumoHorasDiaProps {
  resumo: ResumoHorasDiaType | null;
  /** Nome exibido antes das horas (ex.: a organização do resumo). */
  rotulo?: string;
}

export function ResumoHorasDia({ resumo, rotulo }: ResumoHorasDiaProps) {
  if (!resumo) return null;

  return (
    <div role="status" className="d-flex flex-wrap align-items-center gap-2 mb-2">
      {rotulo && <span className="fw-semibold small">{rotulo}</span>}
      <span className={`badge ${resumo.completo ? 'text-bg-success' : 'text-bg-warning'}`}>
        {resumo.horasTotais}h{resumo.horasContratadas !== null ? ` / ${resumo.horasContratadas}h` : ''}
      </span>
      {!resumo.completo && resumo.mensagem && <span className="text-warning-emphasis small">{resumo.mensagem}</span>}
    </div>
  );
}
