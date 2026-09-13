import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { ProtectedRoute } from './ProtectedRoute';
import { useAuth } from '../context/AuthContext';

vi.mock('../context/AuthContext');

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
  it('should redirect to login when not authenticated', () => {
    vi.mocked(useAuth).mockReturnValue({
      usuario: null,
      isAuthenticated: false,
      login: vi.fn(),
      logout: vi.fn(),
      autenticarComResultado: vi.fn(),
    });

    renderComRota();

    expect(screen.getByText('Tela de Login')).toBeInTheDocument();
  });

  it('should redirect to home when profile is not allowed', () => {
    vi.mocked(useAuth).mockReturnValue({
      usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: 'p1', nome: 'Colaborador', email: 'c@a.com', perfil: 'Colaborador' },
      isAuthenticated: true,
      login: vi.fn(),
      logout: vi.fn(),
      autenticarComResultado: vi.fn(),
    });

    renderComRota();

    expect(screen.getByText('Home')).toBeInTheDocument();
  });

  it('should render the route when profile is allowed', () => {
    vi.mocked(useAuth).mockReturnValue({
      usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: null, nome: 'Admin', email: 'a@a.com', perfil: 'Administrador' },
      isAuthenticated: true,
      login: vi.fn(),
      logout: vi.fn(),
      autenticarComResultado: vi.fn(),
    });

    renderComRota();

    expect(screen.getByText('Area Privada')).toBeInTheDocument();
  });
});
