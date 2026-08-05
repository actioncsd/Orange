import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { ResumoHorasDia } from './ResumoHorasDia';

describe('ResumoHorasDia', () => {
  it('should render nothing when resumo is null', () => {
    const { container } = render(<ResumoHorasDia resumo={null} />);

    expect(container).toBeEmptyDOMElement();
  });

  it('should show the warning message when hours are incomplete', () => {
    render(<ResumoHorasDia resumo={{ horasTotais: 4, horasContratadas: 8, completo: false, mensagem: 'Completar 8 horas diárias' }} />);

    expect(screen.getByText('Completar 8 horas diárias')).toBeInTheDocument();
  });

  it('should not show a warning when hours are complete', () => {
    render(<ResumoHorasDia resumo={{ horasTotais: 8, horasContratadas: 8, completo: true, mensagem: null }} />);

    expect(screen.queryByText(/Completar/)).not.toBeInTheDocument();
  });
});
