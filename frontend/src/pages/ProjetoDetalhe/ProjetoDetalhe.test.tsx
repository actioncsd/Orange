import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ProjetoDetalhe } from './ProjetoDetalhe';
import { projetosService } from '../../shared/services/projetosService';
import { convitesService } from '../../shared/services/convitesService';
import { useAuth } from '../../shared/context/AuthContext';
import { ToastProvider } from '../../shared/context/ToastContext';
import type { Perfil } from '../../shared/types/Auth';
import type { AlocacaoEquipe } from '../../shared/types/Equipe';
import type { ProjetoDetalhe as ProjetoDetalheType } from '../../shared/types/Projeto';

vi.mock('../../shared/services/projetosService');
vi.mock('../../shared/services/convitesService');
vi.mock('../../shared/context/AuthContext');

const projeto: ProjetoDetalheType = {
  id: 'proj1', codigoProjeto: 'P001', nome: 'Portal', descricao: '', tipoDeProjetoId: 't1', tipoProjeto: 'Projeto Fechado',
  tipoProjetoSigla: 'PF', controlaCustoEVenda: true, contaId: 'c1', contaNome: 'Cliente X',
  gerenteResponsavelId: 'g1', gerenteNome: 'Gestora',
  gerentes: [
    { tipoGerenteId: 'tg1', tipoGerenteNome: 'Gerente de Projeto', parceiroId: 'g1', parceiroNome: 'Gestora', obrigatorio: true },
    { tipoGerenteId: 'tg2', tipoGerenteNome: 'Gerente Técnico', parceiroId: 'g2', parceiroNome: 'Bruno', obrigatorio: false },
  ],
  codigoProposta: null, arquivoProposta: null,
  custoComercialPlanejado: 1000, valorVenda: 2000, impostos: 200,
  margemPlanejada: 800, ativo: true, podeEditarCadastro: false,
};

const alocacao: AlocacaoEquipe = {
  id: 'a1', projetoId: 'proj1', parceiroId: 'p1', nome: 'Ana Souza', email: 'ana@action.com', funcao: 'Desenvolvedor', perfil: 'Colaborador',
  possuiAcesso: true, membroAtivo: true, quantidadeHorasParceiro: 40, custoHoraParceiro: null, custoHoraEfetivo: 50,
  custoParceiroProjeto: 2000, horasApontadas: 10, ativo: true,
};

function mockPerfil(perfil: Perfil) {
  vi.mocked(useAuth).mockReturnValue({
    usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: 'g1', nome: 'Gestora', email: 'g@action.com', perfil },
    organizacoes: [], ehAdminPlataforma: false, isAuthenticated: true, carregando: false,
    login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao: vi.fn(),
  });
}

function renderizar() {
  return render(
    <ToastProvider>
      <MemoryRouter initialEntries={['/projetos/proj1']}>
        <Routes>
          <Route path="/projetos/:id" element={<ProjetoDetalhe />} />
        </Routes>
      </MemoryRouter>
    </ToastProvider>,
  );
}

describe('ProjetoDetalhe', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(projetosService.obter).mockResolvedValue(projeto);
    vi.mocked(projetosService.listarEquipe).mockResolvedValue([alocacao]);
    vi.mocked(convitesService.listar).mockResolvedValue([]);
  });

  it('should open on the team tab with hours consumption and the pending invites of the project', async () => {
    mockPerfil('Gestor');

    renderizar();

    expect(await screen.findByRole('heading', { name: 'P001 — Portal' })).toBeInTheDocument();
    expect(screen.getByRole('tab', { name: 'Equipe' })).toHaveAttribute('aria-selected', 'true');
    const linha = (await screen.findByText('Ana Souza')).closest('tr')!;
    expect(within(linha).getByRole('progressbar')).toHaveAttribute('aria-valuenow', '25');
    expect(convitesService.listar).toHaveBeenCalledWith({ projetoId: 'proj1', apenasPendentes: true });

    await userEvent.click(screen.getByRole('tab', { name: 'Visão geral' }));
    expect(screen.getByText('Custo planejado da equipe')).toBeInTheDocument();
  });

  it('should show the type and every manager of the project, and hide values when the type does not control them', async () => {
    mockPerfil('Gestor');
    vi.mocked(projetosService.obter).mockResolvedValue({
      ...projeto, controlaCustoEVenda: false, custoComercialPlanejado: null, valorVenda: null, impostos: null, margemPlanejada: null,
    });

    renderizar();
    expect(await screen.findByText(/Gerente de Projeto: Gestora · Gerente Técnico: Bruno/)).toBeInTheDocument();

    await userEvent.click(screen.getByRole('tab', { name: 'Visão geral' }));
    const painel = screen.getByRole('tabpanel');
    expect(within(painel).getByText('Projeto Fechado')).toBeInTheDocument();
    expect(within(painel).getByText('Gerente Técnico')).toBeInTheDocument();
    expect(within(painel).getByText('Bruno')).toBeInTheDocument();
    expect(within(painel).queryByText('Valor de venda')).not.toBeInTheDocument();
  });

  it('should restrict a manager to invite collaborators to this project only', async () => {
    mockPerfil('Gestor');
    vi.mocked(convitesService.enviar).mockResolvedValue({ alocadoDiretamente: false, mensagem: 'Convite enviado.', convite: null });

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: /Convidar por e-mail/ }));

    expect(screen.getByLabelText('Perfil de acesso')).toBeDisabled();
    expect(screen.queryByLabelText('Projeto')).not.toBeInTheDocument();

    await userEvent.type(screen.getByLabelText('E-mail'), 'nova@empresa.com.br');
    await userEvent.type(screen.getByLabelText('Custo hora (R$)'), '60');
    await userEvent.type(screen.getByLabelText('Horas planejadas no projeto'), '30');
    await userEvent.click(screen.getByRole('button', { name: 'Enviar convite' }));

    expect(convitesService.enviar).toHaveBeenCalledWith(expect.objectContaining({
      email: 'nova@empresa.com.br', perfil: 'Colaborador', projetoId: 'proj1', horasPlanejadas: 30,
    }));
  });

  it('should let the project manager see the proposal and download its file', async () => {
    mockPerfil('Gestor');
    const conteudo = new Blob(['pdf']);
    vi.mocked(projetosService.obter).mockResolvedValue({
      ...projeto, codigoProposta: 'PROP-0045',
      arquivoProposta: { nome: 'proposta-alfa.pdf', contentType: 'application/pdf', tamanho: 2.1 * 1024 * 1024 },
    });
    vi.mocked(projetosService.baixarProposta).mockResolvedValue(conteudo);
    URL.createObjectURL = vi.fn(() => 'blob:proposta');
    URL.revokeObjectURL = vi.fn();
    const clique = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

    renderizar();
    await userEvent.click(await screen.findByRole('tab', { name: 'Visão geral' }));

    const painel = screen.getByRole('tabpanel');
    expect(within(painel).getByText('PROP-0045')).toBeInTheDocument();
    expect(within(painel).getByText(/proposta-alfa\.pdf · 2,1 MB/)).toBeInTheDocument();

    await userEvent.click(within(painel).getByRole('button', { name: 'Baixar proposta-alfa.pdf' }));

    expect(projetosService.baixarProposta).toHaveBeenCalledWith('proj1');
    expect(URL.createObjectURL).toHaveBeenCalledWith(conteudo);
    expect(clique).toHaveBeenCalled();
    clique.mockRestore();
  });

  it('should show the error when the proposal cannot be downloaded', async () => {
    mockPerfil('Gestor');
    vi.mocked(projetosService.obter).mockResolvedValue({
      ...projeto, arquivoProposta: { nome: 'proposta-alfa.pdf', contentType: 'application/pdf', tamanho: 1024 },
    });
    vi.mocked(projetosService.baixarProposta).mockRejectedValue(new Error('403'));

    renderizar();
    await userEvent.click(await screen.findByRole('tab', { name: 'Visão geral' }));
    await userEvent.click(screen.getByRole('button', { name: 'Baixar proposta-alfa.pdf' }));

    expect(await screen.findByText('Não foi possível baixar a proposta.')).toBeInTheDocument();
  });

  it('should show the API message when the project is not accessible', async () => {
    mockPerfil('Gestor');
    vi.mocked(projetosService.obter).mockRejectedValue(new Error('403'));

    renderizar();

    expect(await screen.findByRole('alert')).toHaveTextContent('Projeto não encontrado.');
    expect(screen.getByRole('link', { name: 'Voltar para Projetos' })).toBeInTheDocument();
  });
});
