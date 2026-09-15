import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Apontamentos } from './Apontamentos';
import { parceirosService } from '../../shared/services/parceirosService';
import { projetosService } from '../../shared/services/projetosService';
import { apontamentosService } from '../../shared/services/apontamentosService';
import { AuthProvider } from '../../shared/context/AuthContext';
import { ToastProvider } from '../../shared/context/ToastContext';
import { authService } from '../../shared/services/authService';

vi.mock('../../shared/services/parceirosService');
vi.mock('../../shared/services/projetosService');
vi.mock('../../shared/services/apontamentosService');
vi.mock('../../shared/services/authService');

const parceiro = { id: 'p1', organizacaoId: 'o1', nome: 'Fulano', cpf: '111.111.111-11', tipoContrato: 'CltPj8Horas' as const, funcao: 'Desenvolvedor' as const, custoHora: 50, ativo: true };
const projeto = {
  id: 'proj1',
  organizacaoId: 'o1',
  contaId: 'c1',
  codigoProjeto: 'P001',
  nome: 'Projeto X',
  descricao: '',
  gerenteResponsavelId: 'g1',
  tipoProjeto: 'Ams' as const,
  custoComercialPlanejado: 1000,
  valorVenda: 2000,
  impostos: 100,
  margemPlanejada: 900,
  ativo: true,
};

function renderComoAdministrador() {
  vi.mocked(authService.obterTokenCsrf).mockResolvedValue();
  vi.mocked(authService.obterSessao).mockResolvedValue({
    usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: null, nome: 'Admin', email: 'admin@action.com', perfil: 'Administrador' },
    ehAdminPlataforma: false,
    organizacoes: [{ id: 'o1', nome: 'Org', perfil: 'Administrador' }],
  });
  return render(
    <ToastProvider>
      <AuthProvider>
        <Apontamentos />
      </AuthProvider>
    </ToastProvider>,
  );
}

describe('Apontamentos page', () => {
  beforeEach(() => {
    vi.mocked(parceirosService.search).mockResolvedValue([parceiro]);

    vi.mocked(parceirosService.listProjetosVinculados).mockResolvedValue([projeto]);

    vi.mocked(projetosService.search).mockResolvedValue([projeto]);
    vi.mocked(apontamentosService.listByParceiroEData).mockResolvedValue([]);
    vi.mocked(apontamentosService.resumoDia).mockResolvedValue({ horasTotais: 4, horasContratadas: 8, completo: false, mensagem: 'Completar 8 horas diárias' });
  });

  it('should create an apontamento and display the daily summary', async () => {
    vi.mocked(apontamentosService.create).mockResolvedValue({
      id: 'a1', parceiroId: 'p1', dataApontamento: '2026-08-04', projetoId: 'proj1', descricaoAtividade: 'Dev', horasAlocadas: 4,
    });

    renderComoAdministrador();

    await screen.findByText('Fulano');

    await userEvent.selectOptions(screen.getByLabelText('Consultor'), 'p1');
    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'proj1');
    await userEvent.type(screen.getByLabelText('Descrição da atividade'), 'Dev');
    await userEvent.type(screen.getByLabelText('Horas alocadas'), '04:00');
    await userEvent.click(screen.getByRole('button', { name: 'Apontar' }));

    expect(screen.getAllByText('Completar 8 horas diárias')).toHaveLength(2);
  });
});
