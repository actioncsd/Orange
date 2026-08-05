import type { ResumoHorasDia as ResumoHorasDiaType } from '../../../../shared/types/Apontamento';

interface ResumoHorasDiaProps {
  resumo: ResumoHorasDiaType | null;
}

export function ResumoHorasDia({ resumo }: ResumoHorasDiaProps) {
  if (!resumo) return null;

  return (
    <div role="status" className="d-flex align-items-center gap-2 mb-3">
      <span className={`badge ${resumo.completo ? 'text-bg-success' : 'text-bg-warning'}`}>
        {resumo.horasTotais}h{resumo.horasContratadas !== null ? ` / ${resumo.horasContratadas}h` : ''}
      </span>
      {!resumo.completo && resumo.mensagem && <span className="text-warning-emphasis small">{resumo.mensagem}</span>}
    </div>
  );
}
