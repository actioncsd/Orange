import { useState } from 'react';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AxiosError, AxiosHeaders } from 'axios';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthProvider, useAuth } from './AuthContext';
import { authService } from '../services/authService';
import { SessaoNaoGuardadaError } from '../services/erros';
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
  const [erroDoLogin, setErroDoLogin] = useState('');

  if (carregando) return <span>carregando</span>;

  function entrar() {
    setErroDoLogin('');
    login('admin@action.com', 'SenhaForte123')
      .catch((erro) => setErroDoLogin(erro instanceof SessaoNaoGuardadaError ? 'sessao-nao-guardada' : 'outro-erro'));
  }

  return (
    <div>
      <span>{isAuthenticated ? 'autenticado' : 'anonimo'}</span>
      <span>erro:{erroDoLogin}</span>
      <span>{usuario?.nome}</span>
      <span>organizacao:{usuario?.organizacaoId}</span>
      <span>perfil:{usuario?.perfil}</span>
      <span>total:{organizacoes.length}</span>
      <button onClick={entrar}>Entrar</button>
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
    // Sem sessão na abertura; depois do login, a confirmação encontra o cookie guardado.
    vi.mocked(authService.obterSessao).mockRejectedValueOnce(new Error('401')).mockResolvedValue(sessaoNa(organizacaoA));
    vi.mocked(authService.login).mockResolvedValue(sessaoNa(organizacaoA));

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Entrar' }));

    expect(await screen.findByText('autenticado')).toBeInTheDocument();
    expect(screen.getByText('Admin')).toBeInTheDocument();
    expect(localStorage.length).toBe(0);
  });

  it('should report when the browser discards the session cookie after a valid login', async () => {
    // Login aceito pela API, mas o navegador não guardou o cookie: a confirmação volta 401.
    const naoAutorizado = new AxiosError('401', '401', undefined, null, {
      status: 401, statusText: 'Unauthorized', data: null, headers: new AxiosHeaders(), config: { headers: new AxiosHeaders() },
    });
    vi.mocked(authService.obterSessao).mockRejectedValue(naoAutorizado);
    vi.mocked(authService.login).mockResolvedValue(sessaoNa(organizacaoA));

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Entrar' }));

    expect(await screen.findByText('erro:sessao-nao-guardada')).toBeInTheDocument();
    expect(screen.getByText('anonimo')).toBeInTheDocument();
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
