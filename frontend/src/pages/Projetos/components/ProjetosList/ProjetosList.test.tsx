import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { ProjetosList } from './ProjetosList';

describe('ProjetosList', () => {
  it('should show empty message when there are no projetos', () => {
    render(<ProjetosList projetos={[]} onEditar={vi.fn()} onAtivar={vi.fn()} onInativar={vi.fn()} />);

    expect(screen.getByText('Nenhum projeto encontrado.')).toBeInTheDocument();
  });

  it('should render projetos', () => {
    render(
      <ProjetosList
        projetos={[{
          id: 'proj1', contaId: 'c1', codigoProjeto: 'P001', nome: 'Projeto X', descricao: '',
          gerenteResponsavelId: 'g1', organizacaoId: 'o1', tipoProjeto: 'Ams',
          custoComercialPlanejado: 1000, valorVenda: 2000, impostos: 100, margemPlanejada: 900, ativo: true,
        }]}
        onEditar={vi.fn()}
        onAtivar={vi.fn()}
        onInativar={vi.fn()}
      />,
    );

    expect(screen.getByText('P001')).toBeInTheDocument();
    expect(screen.getByText('Projeto X')).toBeInTheDocument();
  });
});
