import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AceitarConvite } from './AceitarConvite';
import { convitesService } from '../../shared/services/convitesService';
import { useAuth } from '../../shared/context/AuthContext';
import type { ConviteParaAceite } from '../../shared/types/Convite';

vi.mock('../../shared/services/convitesService');
vi.mock('../../shared/context/AuthContext');

const recarregarSessao = vi.fn();

const convite: ConviteParaAceite = {
  email: 'pessoa@empresa.com.br',
  organizacaoNome: 'Org Beta',
  projetoId: 'proj1',
  projetoNome: 'Projeto Mobile',
  codigoProjeto: 'PRJ-1',
  perfil: 'Colaborador',
  funcao: 'Qa',
  tipoContrato: 'CltPj8Horas',
  dataExpiracao: '2026-09-17T12:00:00Z',
  contaExistente: false,
};

function renderizar(url = '/convite?token=abc') {
  return render(
    <MemoryRouter initialEntries={[url]}>
      <Routes>
        <Route path="/convite" element={<AceitarConvite />} />
        <Route path="/" element={<div>Minha área</div>} />
      </Routes>
    </MemoryRouter>,
  );
}

describe('AceitarConvite', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    recarregarSessao.mockResolvedValue(undefined);
    vi.mocked(useAuth).mockReturnValue({
      usuario: null, organizacoes: [], ehAdminPlataforma: false, isAuthenticated: false, carregando: false,
      login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao,
    });
  });

  it('should show the conditions defined by the inviter and create the account', async () => {
    vi.mocked(convitesService.obterParaAceite).mockResolvedValue(convite);
    vi.mocked(convitesService.aceitarComNovaConta).mockResolvedValue({} as never);

    renderizar();

    expect(await screen.findByText('Convite para Org Beta')).toBeInTheDocument();
    expect(screen.getByText('PRJ-1 - Projeto Mobile')).toBeInTheDocument();
    expect(screen.getByText('QA')).toBeInTheDocument();
    expect(screen.queryByLabelText(/Tipo de contrato/)).not.toBeInTheDocument();

    await userEvent.type(screen.getByLabelText('Nome'), 'Fulana de Tal');
    await userEvent.type(screen.getByLabelText('CPF'), '52998224725');
    await userEvent.type(screen.getByLabelText('Senha'), 'SenhaForte123');
    await userEvent.type(screen.getByLabelText('Confirmar senha'), 'SenhaForte123');
    await userEvent.click(screen.getByRole('button', { name: 'Criar conta e aceitar convite' }));

    expect(convitesService.aceitarComNovaConta).toHaveBeenCalledWith('abc', {
      nome: 'Fulana de Tal', cpf: '529.982.247-25', senha: 'SenhaForte123', confirmarSenha: 'SenhaForte123',
    });
    expect(await screen.findByText('Minha área')).toBeInTheDocument();
    expect(recarregarSessao).toHaveBeenCalled();
  });

  it('should only ask for the password when the e-mail already has an account', async () => {
    vi.mocked(convitesService.obterParaAceite).mockResolvedValue({ ...convite, contaExistente: true });
    vi.mocked(convitesService.aceitarComContaExistente).mockResolvedValue({} as never);

    renderizar();

    await userEvent.type(await screen.findByLabelText('Senha'), 'SenhaForte123');
    expect(screen.queryByLabelText('CPF')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Entrar e aceitar convite' }));

    expect(convitesService.aceitarComContaExistente).toHaveBeenCalledWith('abc', 'SenhaForte123');
  });

  it('should not submit a new account with mismatched passwords', async () => {
    vi.mocked(convitesService.obterParaAceite).mockResolvedValue(convite);

    renderizar();

    await userEvent.type(await screen.findByLabelText('Nome'), 'Fulana');
    await userEvent.type(screen.getByLabelText('CPF'), '52998224725');
    await userEvent.type(screen.getByLabelText('Senha'), 'SenhaForte123');
    await userEvent.type(screen.getByLabelText('Confirmar senha'), 'OutraSenha123');
    await userEvent.click(screen.getByRole('button', { name: 'Criar conta e aceitar convite' }));

    expect(screen.getByRole('alert')).toHaveTextContent('As senhas não coincidem.');
    expect(convitesService.aceitarComNovaConta).not.toHaveBeenCalled();
  });

  it('should show an error when the link has no token', async () => {
    renderizar('/convite');

    expect(await screen.findByRole('alert')).toHaveTextContent('token não foi informado');
    expect(convitesService.obterParaAceite).not.toHaveBeenCalled();
  });
});
