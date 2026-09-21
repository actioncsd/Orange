import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { OrganizacaoSwitcher } from './OrganizacaoSwitcher';
import { useAuth } from '../../shared/context/AuthContext';
import { ToastProvider } from '../../shared/context/ToastContext';

vi.mock('../../shared/context/AuthContext');

const trocarOrganizacao = vi.fn();

function renderizar() {
  return render(
    <ToastProvider>
      <MemoryRouter initialEntries={['/projetos']}>
        <Routes>
          <Route path="*" element={<OrganizacaoSwitcher />} />
          <Route path="/organizacoes/nova" element={<div>Tela Nova Organização</div>} />
        </Routes>
      </MemoryRouter>
    </ToastProvider>,
  );
}

describe('OrganizacaoSwitcher', () => {
  beforeEach(() => {
    trocarOrganizacao.mockReset();
    vi.mocked(useAuth).mockReturnValue({
      usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: 'p1', nome: 'Ana', email: 'ana@action.com', perfil: 'Administrador' },
      organizacoes: [
        { id: 'o1', nome: 'Org A', perfil: 'Administrador' },
        { id: 'o2', nome: 'Org B', perfil: 'Colaborador' },
      ],
      ehAdminPlataforma: false,
      isAuthenticated: true,
      carregando: false,
      login: vi.fn(),
      logout: vi.fn(),
      trocarOrganizacao,
      recarregarSessao: vi.fn(),
    });
  });

  it('should show the active organization and list all organizations with their profiles', async () => {
    renderizar();

    await userEvent.click(screen.getByRole('button', { name: 'Organização ativa' }));

    expect(screen.getByRole('menuitemradio', { name: /Org A/ })).toHaveAttribute('aria-checked', 'true');
    expect(screen.getByRole('menuitemradio', { name: /Org B/ })).toHaveTextContent('Colaborador');
  });

  it('should switch to the selected organization', async () => {
    trocarOrganizacao.mockResolvedValue(undefined);
    renderizar();

    await userEvent.click(screen.getByRole('button', { name: 'Organização ativa' }));
    await userEvent.click(screen.getByRole('menuitemradio', { name: /Org B/ }));

    expect(trocarOrganizacao).toHaveBeenCalledWith('o2');
  });

  it('should not call the server when selecting the organization that is already active', async () => {
    renderizar();

    await userEvent.click(screen.getByRole('button', { name: 'Organização ativa' }));
    await userEvent.click(screen.getByRole('menuitemradio', { name: /Org A/ }));

    expect(trocarOrganizacao).not.toHaveBeenCalled();
  });
});
