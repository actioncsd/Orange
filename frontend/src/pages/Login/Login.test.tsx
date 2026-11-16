import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Login } from './Login';
import { useAuth } from '../../shared/context/AuthContext';
import { SessaoNaoGuardadaError } from '../../shared/services/erros';

vi.mock('../../shared/context/AuthContext');

const login = vi.fn();

function renderizar() {
  vi.mocked(useAuth).mockReturnValue({
    usuario: null, organizacoes: [], ehAdminPlataforma: false, isAuthenticated: false, carregando: false,
    login, logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao: vi.fn(),
  });

  return render(
    <MemoryRouter>
      <Login />
    </MemoryRouter>,
  );
}

async function entrar() {
  await userEvent.type(screen.getByLabelText('Email'), 'admin@action.com');
  await userEvent.type(screen.getByLabelText('Senha'), 'SenhaForte123');
  await userEvent.click(screen.getByRole('button', { name: 'Entrar' }));
}

describe('Login', () => {
  beforeEach(() => vi.resetAllMocks());

  it('should explain when the browser blocked the session cookie', async () => {
    login.mockRejectedValue(new SessaoNaoGuardadaError());

    renderizar();
    await entrar();

    expect(await screen.findByText(/bloqueia cookies de outro site/)).toBeInTheDocument();
  });

  it('should link to the signup page and back to the landing page', () => {
    renderizar();

    expect(screen.getByRole('link', { name: 'Criar conta' })).toHaveAttribute('href', '/registrar');
    expect(screen.getByRole('link', { name: /Voltar ao início/ })).toHaveAttribute('href', '/');
  });

  it('should keep the generic message for wrong credentials', async () => {
    login.mockRejectedValue(new Error('401'));

    renderizar();
    await entrar();

    expect(await screen.findByText('Email ou senha inválidos.')).toBeInTheDocument();
  });
});
