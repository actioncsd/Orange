import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthProvider, useAuth } from './AuthContext';
import { authService } from '../services/authService';
import type { Sessao } from '../types/Auth';

vi.mock('../services/authService');

const organizacaoA = { id: 'o1', nome: 'Org A', perfil: 'Administrador' as const };
const organizacaoB = { id: 'o2', nome: 'Org B', perfil: 'Colaborador' as const };

function sessaoNa(organizacao: typeof organizacaoA | typeof organizacaoB): Sessao {
  return {
    usuario: { id: 'u1', organizacaoId: organizacao.id, parceiroId: 'p1', nome: 'Admin', email: 'admin@action.com', perfil: organizacao.perfil },
    ehAdminPlataforma: false,
    organizacoes: [organizacaoA, organizacaoB],
  };
}

function Consumidor() {
  const { usuario, isAuthenticated, carregando, organizacoes, login, logout, trocarOrganizacao } = useAuth();

  if (carregando) return <span>carregando</span>;

  return (
    <div>
      <span>{isAuthenticated ? 'autenticado' : 'anonimo'}</span>
      <span>{usuario?.nome}</span>
      <span>organizacao:{usuario?.organizacaoId}</span>
      <span>perfil:{usuario?.perfil}</span>
      <span>total:{organizacoes.length}</span>
      <button onClick={() => login('admin@action.com', 'SenhaForte123')}>Entrar</button>
      <button onClick={() => trocarOrganizacao('o2')}>Trocar</button>
      <button onClick={logout}>Sair</button>
    </div>
  );
}

function renderizar() {
  return render(
    <AuthProvider>
      <Consumidor />
    </AuthProvider>,
  );
}

describe('AuthContext', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    localStorage.clear();
    vi.mocked(authService.obterTokenCsrf).mockResolvedValue();
  });

  it('should wait for the cookie session and stay anonymous when there is none', async () => {
    vi.mocked(authService.obterSessao).mockRejectedValue(new Error('401'));

    renderizar();

    expect(screen.getByText('carregando')).toBeInTheDocument();
    expect(await screen.findByText('anonimo')).toBeInTheDocument();
  });

  it('should restore the session from the server on startup', async () => {
    vi.mocked(authService.obterSessao).mockResolvedValue(sessaoNa(organizacaoA));

    renderizar();

    expect(await screen.findByText('autenticado')).toBeInTheDocument();
    expect(screen.getByText('organizacao:o1')).toBeInTheDocument();
    expect(screen.getByText('total:2')).toBeInTheDocument();
    expect(authService.obterTokenCsrf).toHaveBeenCalled();
  });

  it('should authenticate after login without storing anything in localStorage', async () => {
    vi.mocked(authService.obterSessao).mockRejectedValue(new Error('401'));
    vi.mocked(authService.login).mockResolvedValue(sessaoNa(organizacaoA));

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Entrar' }));

    expect(await screen.findByText('autenticado')).toBeInTheDocument();
    expect(screen.getByText('Admin')).toBeInTheDocument();
    expect(localStorage.length).toBe(0);
  });

  it('should switch the active organization and its profile', async () => {
    vi.mocked(authService.obterSessao).mockResolvedValue(sessaoNa(organizacaoA));
    vi.mocked(authService.trocarOrganizacao).mockResolvedValue(sessaoNa(organizacaoB));

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Trocar' }));

    expect(await screen.findByText('organizacao:o2')).toBeInTheDocument();
    expect(screen.getByText('perfil:Colaborador')).toBeInTheDocument();
    expect(authService.trocarOrganizacao).toHaveBeenCalledWith('o2');
  });

  it('should end the session on the server and clear the state on logout', async () => {
    vi.mocked(authService.obterSessao).mockResolvedValue(sessaoNa(organizacaoA));
    vi.mocked(authService.logout).mockResolvedValue();

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Sair' }));

    expect(await screen.findByText('anonimo')).toBeInTheDocument();
    expect(authService.logout).toHaveBeenCalled();
  });

  it('should clear the state on logout even when the server session already expired', async () => {
    vi.mocked(authService.obterSessao).mockResolvedValue(sessaoNa(organizacaoA));
    vi.mocked(authService.logout).mockRejectedValue(new Error('401'));

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Sair' }));

    expect(await screen.findByText('anonimo')).toBeInTheDocument();
  });
});
