import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { ProtectedRoute } from './ProtectedRoute';
import { useAuth } from '../context/AuthContext';
import type { UsuarioAutenticado } from '../types/Auth';

vi.mock('../context/AuthContext');

const colaborador: UsuarioAutenticado = { id: 'u1', organizacaoId: 'o1', parceiroId: 'p1', nome: 'Colaborador', email: 'c@a.com', perfil: 'Colaborador' };
const administrador: UsuarioAutenticado = { id: 'u1', organizacaoId: 'o1', parceiroId: null, nome: 'Admin', email: 'a@a.com', perfil: 'Administrador' };
const adminPlataformaSemOrganizacao: UsuarioAutenticado = { id: 'u9', organizacaoId: null, parceiroId: null, nome: 'Plataforma', email: 'p@a.com', perfil: null };

function mockAuth(usuario: UsuarioAutenticado | null, { carregando = false, ehAdminPlataforma = false } = {}) {
  vi.mocked(useAuth).mockReturnValue({
    usuario,
    organizacoes: [],
    ehAdminPlataforma,
    isAuthenticated: usuario !== null,
    carregando,
    login: vi.fn(),
    logout: vi.fn(),
    trocarOrganizacao: vi.fn(),
    recarregarSessao: vi.fn(),
  });
}

function renderComRota(caminho = '/privado') {
  return render(
    <MemoryRouter initialEntries={[caminho]}>
      <Routes>
        <Route path="/login" element={<div>Tela de Login</div>} />
        <Route element={<ProtectedRoute exigeOrganizacao />}>
          <Route path="/apontamentos" element={<div>Home</div>} />
        </Route>
        <Route element={<ProtectedRoute perfisPermitidos={['Administrador']} />}>
          <Route path="/privado" element={<div>Area Privada</div>} />
        </Route>
        <Route element={<ProtectedRoute exigeAdminPlataforma />}>
          <Route path="/plataforma" element={<div>Backoffice</div>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );
}

describe('ProtectedRoute', () => {
  it('should not redirect while the session is still loading', () => {
    mockAuth(null, { carregando: true });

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
    mockAuth(colaborador);

    renderComRota();

    expect(screen.getByText('Home')).toBeInTheDocument();
  });

  it('should render the route when the profile is allowed', () => {
    mockAuth(administrador);

    renderComRota();

    expect(screen.getByText('Area Privada')).toBeInTheDocument();
  });

  it('should send a platform admin without organization to the backoffice instead of organization pages', () => {
    mockAuth(adminPlataformaSemOrganizacao, { ehAdminPlataforma: true });

    renderComRota('/apontamentos');

    expect(screen.getByText('Backoffice')).toBeInTheDocument();
  });

  it('should keep the backoffice away from organization members', () => {
    mockAuth(administrador);

    renderComRota('/plataforma');

    expect(screen.getByText('Home')).toBeInTheDocument();
  });
});
