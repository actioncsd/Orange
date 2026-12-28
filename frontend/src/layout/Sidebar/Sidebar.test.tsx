import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { Sidebar } from './Sidebar';
import { useAuth } from '../../shared/context/AuthContext';
import type { UsuarioAutenticado } from '../../shared/types/Auth';

vi.mock('../../shared/context/AuthContext');

function renderizar(usuario: UsuarioAutenticado, ehAdminPlataforma: boolean) {
  vi.mocked(useAuth).mockReturnValue({
    usuario, organizacoes: [], ehAdminPlataforma, isAuthenticated: true, carregando: false,
    login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao: vi.fn(),
  });

  return render(
    <MemoryRouter>
      <Sidebar aberta={false} onFechar={vi.fn()} />
    </MemoryRouter>,
  );
}

describe('Sidebar', () => {
  it('should show only the backoffice to a platform admin without an organization', () => {
    renderizar({ id: 'u1', organizacaoId: null, parceiroId: null, nome: 'Plataforma', email: 'p@x.com', perfil: null }, true);

    expect(screen.getByRole('group', { name: 'Plataforma' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Organizações' })).toHaveAttribute('href', '/plataforma');
    expect(screen.queryByRole('group', { name: 'Minha área' })).not.toBeInTheDocument();
    expect(screen.queryByRole('group', { name: 'Gestão' })).not.toBeInTheDocument();
  });

  it('should show organization sections by profile and hide the backoffice from regular members', () => {
    renderizar({ id: 'u2', organizacaoId: 'o1', parceiroId: 'p1', nome: 'Gestora', email: 'g@x.com', perfil: 'Gestor' }, false);

    expect(screen.getByRole('link', { name: 'Projetos' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Equipe' })).not.toBeInTheDocument();
    expect(screen.queryByRole('group', { name: 'Plataforma' })).not.toBeInTheDocument();
  });

  it('should show the settings menu only to administrators', () => {
    const { unmount } = renderizar({ id: 'u4', organizacaoId: 'o1', parceiroId: 'p4', nome: 'Admin', email: 'a@x.com', perfil: 'Administrador' }, false);

    expect(screen.getByRole('link', { name: 'Tipos de Gerente' })).toHaveAttribute('href', '/configuracoes/tipos-gerente');
    expect(screen.getByRole('link', { name: 'Tipos de Projeto' })).toHaveAttribute('href', '/configuracoes/tipos-projeto');
    unmount();

    renderizar({ id: 'u2', organizacaoId: 'o1', parceiroId: 'p1', nome: 'Gestora', email: 'g@x.com', perfil: 'Gestor' }, false);

    expect(screen.queryByRole('group', { name: 'Configurações' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Tipos de Gerente' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Tipos de Projeto' })).not.toBeInTheDocument();
  });

  it('should show the links matrix to administrators and managers, but not to collaborators', () => {
    const base = { id: 'u5', organizacaoId: 'o1', parceiroId: 'p5', nome: 'Ana', email: 'a@x.com' };

    const admin = renderizar({ ...base, perfil: 'Administrador' }, false);
    expect(screen.getByRole('link', { name: 'Vínculos' })).toHaveAttribute('href', '/equipe/vinculos');
    admin.unmount();

    const gestor = renderizar({ ...base, perfil: 'Gestor' }, false);
    expect(screen.getByRole('link', { name: 'Vínculos' })).toBeInTheDocument();
    gestor.unmount();

    renderizar({ ...base, perfil: 'Colaborador' }, false);
    expect(screen.queryByRole('link', { name: 'Vínculos' })).not.toBeInTheDocument();
  });

  it('should show both areas to a platform admin who is also a member of an organization', () => {
    renderizar({ id: 'u3', organizacaoId: 'o1', parceiroId: 'p3', nome: 'Ana', email: 'a@x.com', perfil: 'Colaborador' }, true);

    expect(screen.getByRole('group', { name: 'Minha área' })).toBeInTheDocument();
    expect(screen.getByRole('group', { name: 'Plataforma' })).toBeInTheDocument();
    expect(screen.getByText('Admin da plataforma')).toBeInTheDocument();
  });
});
