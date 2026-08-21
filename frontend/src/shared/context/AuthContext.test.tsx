import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthProvider, useAuth } from './AuthContext';
import { authService } from '../services/authService';

vi.mock('../services/authService');

function Consumidor() {
  const { usuario, isAuthenticated, login, logout } = useAuth();
  return (
    <div>
      <span>{isAuthenticated ? 'autenticado' : 'anonimo'}</span>
      <span>{usuario?.nome}</span>
      <button onClick={() => login('admin@action.com', 'SenhaForte123')}>Entrar</button>
      <button onClick={logout}>Sair</button>
    </div>
  );
}

describe('AuthContext', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('should start unauthenticated when there is no stored session', () => {
    render(
      <AuthProvider>
        <Consumidor />
      </AuthProvider>,
    );

    expect(screen.getByText('anonimo')).toBeInTheDocument();
  });

  it('should authenticate and persist the session after login', async () => {
    vi.mocked(authService.login).mockResolvedValue({
      token: 'jwt-token',
      expiraEm: new Date().toISOString(),
      usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: null, nome: 'Admin', email: 'admin@action.com', perfil: 'Administrador' },
    });

    render(
      <AuthProvider>
        <Consumidor />
      </AuthProvider>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByText('autenticado')).toBeInTheDocument();
    expect(screen.getByText('Admin')).toBeInTheDocument();
    expect(localStorage.getItem('action-orange:token')).toBe('jwt-token');
  });

  it('should clear the session on logout', async () => {
    vi.mocked(authService.login).mockResolvedValue({
      token: 'jwt-token',
      expiraEm: new Date().toISOString(),
      usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: null, nome: 'Admin', email: 'admin@action.com', perfil: 'Administrador' },
    });

    render(
      <AuthProvider>
        <Consumidor />
      </AuthProvider>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Entrar' }));
    await screen.findByText('autenticado');
    await userEvent.click(screen.getByRole('button', { name: 'Sair' }));

    expect(screen.getByText('anonimo')).toBeInTheDocument();
    expect(localStorage.getItem('action-orange:token')).toBeNull();
  });
});
