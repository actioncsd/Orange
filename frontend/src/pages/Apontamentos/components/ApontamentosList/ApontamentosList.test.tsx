import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { ApontamentosList } from './ApontamentosList';
import type { ApontamentoProjeto } from '../../../../shared/types/Apontamento';
import type { Projeto } from '../../../../shared/types/Projeto';

const projetos: Projeto[] = [
  {
    id: 'proj1',
    organizacaoId: 'o1',
    contaId: 'c1',
    codigoProjeto: 'P001',
    nome: 'Projeto X',
    descricao: '',
    gerenteResponsavelId: 'g1',
    tipoProjeto: 'Ams',
    custoComercialPlanejado: 1000,
    valorVenda: 2000,
    impostos: 100,
    margemPlanejada: 900,
    ativo: true,
  },
];

describe('ApontamentosList', () => {
  it('should show empty message when there are no apontamentos', () => {
    render(<ApontamentosList apontamentos={[]} projetos={projetos} />);

    expect(screen.getByText('Nenhum apontamento para esta data.')).toBeInTheDocument();
  });

  it('should render apontamentos with project name resolved', () => {
    const apontamentos: ApontamentoProjeto[] = [
      { id: 'a1', parceiroId: 'p1', dataApontamento: '2026-08-04', projetoId: 'proj1', descricaoAtividade: 'Dev', horasAlocadas: 4 },
    ];

    render(<ApontamentosList apontamentos={apontamentos} projetos={projetos} />);

    expect(screen.getByText('P001 - Projeto X')).toBeInTheDocument();
    expect(screen.getByText('Dev')).toBeInTheDocument();
  });
});
