import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { ParceirosList } from './ParceirosList';

describe('ParceirosList', () => {
  it('should show empty message when there are no parceiros', () => {
    render(<ParceirosList parceiros={[]} onEditar={vi.fn()} onAtivar={vi.fn()} onInativar={vi.fn()} />);

    expect(screen.getByText('Nenhum parceiro encontrado.')).toBeInTheDocument();
  });

  it('should render parceiros', () => {
    render(
      <ParceirosList
        parceiros={[{ id: 'p1', organizacaoId: 'o1', nome: 'Fulano', cpf: '111.111.111-11', tipoContrato: 'CltPj8Horas', funcao: 'Desenvolvedor', custoHora: 50, ativo: true }]}
        onEditar={vi.fn()}
        onAtivar={vi.fn()}
        onInativar={vi.fn()}
      />,
    );

    expect(screen.getByText('Fulano')).toBeInTheDocument();
  });
});
