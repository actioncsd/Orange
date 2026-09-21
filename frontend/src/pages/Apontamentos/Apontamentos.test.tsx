import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Apontamentos } from './Apontamentos';
import { minhaAreaService } from '../../shared/services/minhaAreaService';
import { ToastProvider } from '../../shared/context/ToastContext';
import type { MeuProjeto } from '../../shared/types/MinhaArea';

vi.mock('../../shared/services/minhaAreaService');

const projetoOrgA: MeuProjeto = {
  organizacaoId: 'o1', organizacaoNome: 'Org A', projetoId: 'proj1', codigoProjeto: 'P001', projetoNome: 'Projeto X',
  horasPlanejadas: 100, horasApontadas: 0, podeApontar: true,
};
const projetoOrgB: MeuProjeto = { ...projetoOrgA, organizacaoId: 'o2', organizacaoNome: 'Org B', projetoId: 'proj2', codigoProjeto: 'P002', projetoNome: 'Projeto Y' };

function renderizar() {
  return render(
    <ToastProvider>
      <MemoryRouter>
        <Apontamentos />
      </MemoryRouter>
    </ToastProvider>,
  );
}

describe('Apontamentos page', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(minhaAreaService.listarApontamentos).mockResolvedValue([]);
    vi.mocked(minhaAreaService.resumoDoDia).mockResolvedValue([
      { organizacaoId: 'o1', organizacaoNome: 'Org A', horasTotais: 4, horasContratadas: 8, completo: false, mensagem: 'Completar 8 horas diárias' },
      { organizacaoId: 'o2', organizacaoNome: 'Org B', horasTotais: 0, horasContratadas: null, completo: true, mensagem: null },
    ]);
  });

  it('should log hours on a project of any organization and show the daily summary per organization', async () => {
    vi.mocked(minhaAreaService.listarProjetos).mockResolvedValue([projetoOrgA, projetoOrgB]);
    vi.mocked(minhaAreaService.registrarApontamento).mockResolvedValue({
      id: 'a1', organizacaoId: 'o2', organizacaoNome: 'Org B', projetoId: 'proj2', codigoProjeto: 'P002', projetoNome: 'Projeto Y',
      dataApontamento: '2026-09-15', descricaoAtividade: 'Dev', horasAlocadas: 4,
    });

    renderizar();

    await userEvent.selectOptions(await screen.findByLabelText('Projeto'), 'proj2');
    await userEvent.type(screen.getByLabelText('Descrição da atividade'), 'Dev');
    await userEvent.type(screen.getByLabelText('Horas alocadas'), '04:00');
    await userEvent.click(screen.getByRole('button', { name: 'Apontar' }));

    expect(minhaAreaService.registrarApontamento).toHaveBeenCalledWith(expect.objectContaining({ projetoId: 'proj2', horasAlocadas: 4 }));
    expect(await screen.findByText('Org A')).toBeInTheDocument();
    expect(screen.getByText('Completar 8 horas diárias')).toBeInTheDocument();
  });

  it('should explain how to get a project when the user has none to log hours on', async () => {
    vi.mocked(minhaAreaService.listarProjetos).mockResolvedValue([{ ...projetoOrgA, podeApontar: false }]);

    renderizar();

    expect(await screen.findByText(/ainda não está alocado/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Apontar' })).not.toBeInTheDocument();
  });
});
