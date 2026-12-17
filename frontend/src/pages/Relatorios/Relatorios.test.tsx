import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Relatorios } from './Relatorios';
import { relatoriosService } from '../../shared/services/relatoriosService';
import { projetosService } from '../../shared/services/projetosService';
import { equipeService } from '../../shared/services/equipeService';
import { useAuth } from '../../shared/context/AuthContext';
import { ToastProvider } from '../../shared/context/ToastContext';
import type { Projeto } from '../../shared/types/Projeto';
import type { RelatorioProjeto } from '../../shared/types/Relatorio';

vi.mock('../../shared/services/relatoriosService');
vi.mock('../../shared/services/projetosService');
vi.mock('../../shared/services/equipeService');
vi.mock('../../shared/services/minhaAreaService');
vi.mock('../../shared/context/AuthContext');

const projeto: Projeto = {
  id: 'proj1', contaId: 'c1', codigoProjeto: 'P001', nome: 'Portal', descricao: '',
  gerenteResponsavelId: 'g1', organizacaoId: 'o1', tipoDeProjetoId: 't1', tipoProjeto: 'Projeto Fechado', tipoProjetoSigla: 'PF',
  controlaCustoEVenda: true, codigoProposta: null, temArquivoProposta: false,
  custoComercialPlanejado: 1000, valorVenda: 2000, impostos: 200, margemPlanejada: 800, ativo: true,
};

const relatorio: RelatorioProjeto = {
  codigoProjeto: 'P001', nomeProjeto: 'Portal', detalhamento: [], totaisPorConsultor: [], horasTotais: 0, custoTotal: 0,
  controlaCustoEVenda: true, custoComercialPlanejado: 1000, valorVenda: 2000, impostos: 200, margemPlanejada: 800,
};

function mockAdmin() {
  vi.mocked(useAuth).mockReturnValue({
    usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: 'g1', nome: 'Admin', email: 'a@action.com', perfil: 'Administrador' },
    organizacoes: [], ehAdminPlataforma: false, isAuthenticated: true, carregando: false,
    login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao: vi.fn(),
  });
}

function renderizar() {
  return render(
    <ToastProvider>
      <MemoryRouter>
        <Relatorios />
      </MemoryRouter>
    </ToastProvider>,
  );
}

describe('Relatorios', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    mockAdmin();
    vi.mocked(projetosService.search).mockResolvedValue([projeto]);
    vi.mocked(equipeService.listar).mockResolvedValue([]);
    vi.mocked(relatoriosService.obterRelatorioProjeto).mockResolvedValue(relatorio);
  });

  it('should show the planned values of a project whose type controls cost and sale', async () => {
    renderizar();

    await userEvent.selectOptions(await screen.findByLabelText('Projeto'), 'proj1');

    expect(await screen.findByRole('heading', { name: 'P001 — Portal' })).toBeInTheDocument();
    expect(screen.getByText('Valores planejados')).toBeInTheDocument();
    expect(screen.getByText('Valor de venda')).toBeInTheDocument();
    expect(screen.getByText('R$ 2.000,00')).toBeInTheDocument();
    expect(screen.getByText('R$ 1.000,00')).toBeInTheDocument();
    expect(screen.getByText('R$ 200,00')).toBeInTheDocument();
    expect(screen.getByText('R$ 800,00')).toBeInTheDocument();
  });

  it('should hide the planned values when the project type does not control cost and sale', async () => {
    vi.mocked(relatoriosService.obterRelatorioProjeto).mockResolvedValue({
      ...relatorio, controlaCustoEVenda: false,
      custoComercialPlanejado: null, valorVenda: null, impostos: null, margemPlanejada: null,
    });

    renderizar();

    await userEvent.selectOptions(await screen.findByLabelText('Projeto'), 'proj1');

    expect(await screen.findByRole('heading', { name: 'P001 — Portal' })).toBeInTheDocument();
    expect(screen.queryByText('Valores planejados')).not.toBeInTheDocument();
    expect(screen.queryByText('Valor de venda')).not.toBeInTheDocument();
  });
});
