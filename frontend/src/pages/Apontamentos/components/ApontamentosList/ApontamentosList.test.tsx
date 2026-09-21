import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { ApontamentosList } from './ApontamentosList';
import type { MeuApontamento } from '../../../../shared/types/MinhaArea';

describe('ApontamentosList', () => {
  it('should show empty message when there are no apontamentos', () => {
    render(<ApontamentosList apontamentos={[]} />);

    expect(screen.getByText('Nenhum apontamento para esta data.')).toBeInTheDocument();
  });

  it('should render apontamentos with their organization and project', () => {
    const apontamentos: MeuApontamento[] = [
      {
        id: 'a1', organizacaoId: 'o1', organizacaoNome: 'Org A', projetoId: 'proj1', codigoProjeto: 'P001', projetoNome: 'Projeto X',
        dataApontamento: '2026-08-04', descricaoAtividade: 'Dev', horasAlocadas: 4,
      },
    ];

    render(<ApontamentosList apontamentos={apontamentos} />);

    expect(screen.getByText('Org A')).toBeInTheDocument();
    expect(screen.getByText('P001 - Projeto X')).toBeInTheDocument();
    expect(screen.getByText('Dev')).toBeInTheDocument();
  });
});
