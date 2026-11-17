import type { ResumoHorasDia as ResumoHorasDiaType } from '../../../../shared/types/Apontamento';
import { formatarHoras } from '../../../../shared/utils/formatters';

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
        {formatarHoras(resumo.horasTotais)}{resumo.horasContratadas !== null ? ` / ${formatarHoras(resumo.horasContratadas)}` : ''}
      </span>
      {!resumo.completo && resumo.mensagem && <span className="text-warning-emphasis small">{resumo.mensagem}</span>}
    </div>
  );
}
