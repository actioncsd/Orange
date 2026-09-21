import { render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { MeusProjetos } from './MeusProjetos';
import { minhaAreaService } from '../../shared/services/minhaAreaService';
import { ToastProvider } from '../../shared/context/ToastContext';

vi.mock('../../shared/services/minhaAreaService');

function renderizar() {
  return render(
    <ToastProvider>
      <MemoryRouter>
        <MeusProjetos />
      </MemoryRouter>
    </ToastProvider>,
  );
}

describe('MeusProjetos', () => {
  beforeEach(() => vi.resetAllMocks());

  it('should group the projects by organization with the hours consumption', async () => {
    vi.mocked(minhaAreaService.listarProjetos).mockResolvedValue([
      { organizacaoId: 'o1', organizacaoNome: 'Org A', projetoId: 'p1', codigoProjeto: 'A1', projetoNome: 'Portal', horasPlanejadas: 100, horasApontadas: 25, podeApontar: true },
      { organizacaoId: 'o2', organizacaoNome: 'Org B', projetoId: 'p2', codigoProjeto: 'B1', projetoNome: 'App', horasPlanejadas: 40, horasApontadas: 40, podeApontar: true },
    ]);

    renderizar();

    const orgA = await screen.findByRole('region', { name: 'Org A' });
    expect(within(orgA).getByText('A1 - Portal')).toBeInTheDocument();
    expect(within(orgA).getByRole('progressbar')).toHaveAttribute('aria-valuenow', '25');
    expect(within(screen.getByRole('region', { name: 'Org B' })).getByText('B1 - App')).toBeInTheDocument();
  });

  it('should show an empty state when the user has no projects', async () => {
    vi.mocked(minhaAreaService.listarProjetos).mockResolvedValue([]);

    renderizar();

    expect(await screen.findByText(/ainda não está alocado em nenhum projeto/)).toBeInTheDocument();
  });
});
