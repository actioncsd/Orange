import type { IconType } from 'react-icons';

interface CardMetricaProps {
  titulo: string;
  valor: string;
  Icon: IconType;
  cor: 'primary' | 'success' | 'warning' | 'info';
}

export function CardMetrica({ titulo, valor, Icon, cor }: CardMetricaProps) {
  return (
    <div className="col">
      <div className="card border-0 shadow-sm h-100">
        <div className="card-body d-flex align-items-center gap-3">
          <span className={`d-inline-flex align-items-center justify-content-center rounded-3 text-bg-${cor}`} style={{ width: 44, height: 44 }}>
            <Icon size={20} aria-hidden="true" />
          </span>
          <div className="min-w-0">
            <div className="text-muted small text-truncate">{titulo}</div>
            <div className="fs-5 fw-semibold">{valor}</div>
          </div>
        </div>
      </div>
    </div>
  );
}
