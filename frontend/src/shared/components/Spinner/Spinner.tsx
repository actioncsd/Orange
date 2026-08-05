interface SpinnerProps {
  /** Ocupa a área toda com altura mínima — usado enquanto a tela carrega pela primeira vez. */
  bloco?: boolean;
  rotulo?: string;
}

export function Spinner({ bloco = false, rotulo = 'Carregando...' }: SpinnerProps) {
  const spinner = (
    <div className="spinner-border text-primary" role="status">
      <span className="visually-hidden">{rotulo}</span>
    </div>
  );

  if (!bloco) return spinner;

  return (
    <div className="d-flex flex-column align-items-center justify-content-center gap-2 py-5" style={{ minHeight: 180 }}>
      {spinner}
      <span className="text-muted small">{rotulo}</span>
    </div>
  );
}
