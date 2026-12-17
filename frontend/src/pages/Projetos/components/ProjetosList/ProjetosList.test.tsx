import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { ProjetosList } from './ProjetosList';
import type { Projeto } from '../../../../shared/types/Projeto';

const projeto: Projeto = {
  id: 'proj1', contaId: 'c1', codigoProjeto: 'P001', nome: 'Projeto X', descricao: '',
  gerenteResponsavelId: 'g1', organizacaoId: 'o1', tipoDeProjetoId: 't1', tipoProjeto: 'Projeto Fechado', tipoProjetoSigla: 'PF',
  controlaCustoEVenda: true, codigoProposta: null, temArquivoProposta: false,
  custoComercialPlanejado: 1000, valorVenda: 2000, impostos: 100, margemPlanejada: 900, ativo: true,
};

function renderizar(props: Partial<Parameters<typeof ProjetosList>[0]> = {}) {
  return render(
    <MemoryRouter>
      <ProjetosList projetos={[projeto]} {...props} />
    </MemoryRouter>,
  );
}

describe('ProjetosList', () => {
  it('should show empty message when there are no projetos', () => {
    renderizar({ projetos: [] });

    expect(screen.getByText('Nenhum projeto encontrado.')).toBeInTheDocument();
  });

  it('should let the administrator edit and toggle the project and open its team', () => {
    renderizar({ podeEditarCadastro: true, onEditar: vi.fn(), onAlternarStatus: vi.fn() });

    expect(screen.getByText('P001')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Equipe de Projeto X' })).toHaveAttribute('href', '/projetos/proj1');
    expect(screen.getByRole('button', { name: 'Editar Projeto X' })).toBeInTheDocument();
    expect(screen.getByRole('switch', { name: 'Inativar Projeto X' })).toBeInTheDocument();
  });

  it('should hide the value columns when no listed project controls cost and sale', () => {
    renderizar({
      projetos: [{ ...projeto, controlaCustoEVenda: false, custoComercialPlanejado: null, valorVenda: null, impostos: null, margemPlanejada: null }],
    });

    expect(screen.queryByText('Valor de Venda')).not.toBeInTheDocument();
    expect(screen.queryByText('Margem Planejada')).not.toBeInTheDocument();
  });

  it('should keep the value columns with a dash for a project whose type does not control them', () => {
    const semControle: Projeto = {
      ...projeto, id: 'proj2', codigoProjeto: 'AMS00001', nome: 'Projeto AMS', controlaCustoEVenda: false,
      custoComercialPlanejado: null, valorVenda: null, impostos: null, margemPlanejada: null,
    };

    renderizar({ projetos: [projeto, semControle] });

    expect(screen.getByText('Valor de Venda')).toBeInTheDocument();
    expect(screen.getByText('Margem Planejada')).toBeInTheDocument();
    expect(screen.getAllByText('—')).toHaveLength(2);
  });

  it('should only open the team for a manager, without editing the project', () => {
    renderizar();

    expect(screen.getByRole('link', { name: 'Equipe de Projeto X' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Editar Projeto X' })).not.toBeInTheDocument();
    expect(screen.queryByRole('switch')).not.toBeInTheDocument();
    expect(screen.getByText('Ativo')).toBeInTheDocument();
  });
});
