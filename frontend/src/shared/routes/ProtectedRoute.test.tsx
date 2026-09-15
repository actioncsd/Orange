import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { ProtectedRoute } from './ProtectedRoute';
import { useAuth } from '../context/AuthContext';
import type { UsuarioAutenticado } from '../types/Auth';

vi.mock('../context/AuthContext');

function mockAuth(usuario: UsuarioAutenticado | null, carregando = false) {
  vi.mocked(useAuth).mockReturnValue({
    usuario,
    organizacoes: [],
    ehAdminPlataforma: false,
    isAuthenticated: usuario !== null,
    carregando,
    login: vi.fn(),
    logout: vi.fn(),
    trocarOrganizacao: vi.fn(),
    recarregarSessao: vi.fn(),
  });
}

function renderComRota() {
  return render(
    <MemoryRouter initialEntries={['/privado']}>
      <Routes>
        <Route path="/login" element={<div>Tela de Login</div>} />
        <Route path="/" element={<div>Home</div>} />
        <Route element={<ProtectedRoute perfisPermitidos={['Administrador']} />}>
          <Route path="/privado" element={<div>Area Privada</div>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );
}

describe('ProtectedRoute', () => {
  it('should not redirect while the session is still loading', () => {
    mockAuth(null, true);

    renderComRota();

    expect(screen.getByRole('status')).toHaveTextContent('Carregando sessão...');
    expect(screen.queryByText('Tela de Login')).not.toBeInTheDocument();
  });

  it('should redirect to login when not authenticated', () => {
    mockAuth(null);

    renderComRota();

    expect(screen.getByText('Tela de Login')).toBeInTheDocument();
  });

  it('should redirect to home when the profile in the active organization is not allowed', () => {
    mockAuth({ id: 'u1', organizacaoId: 'o1', parceiroId: 'p1', nome: 'Colaborador', email: 'c@a.com', perfil: 'Colaborador' });

    renderComRota();

    expect(screen.getByText('Home')).toBeInTheDocument();
  });

  it('should render the route when the profile is allowed', () => {
    mockAuth({ id: 'u1', organizacaoId: 'o1', parceiroId: null, nome: 'Admin', email: 'a@a.com', perfil: 'Administrador' });

    renderComRota();

    expect(screen.getByText('Area Privada')).toBeInTheDocument();
  });
});
