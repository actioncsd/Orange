import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Plataforma } from './Plataforma';
import { plataformaService } from '../../shared/services/plataformaService';
import { ToastProvider } from '../../shared/context/ToastContext';
import type { OrganizacaoPlataforma } from '../../shared/types/Plataforma';

vi.mock('../../shared/services/plataformaService');

const orgAtiva: OrganizacaoPlataforma = {
  id: 'o1', nome: 'Org A', razaoSocial: 'Org A Ltda', cnpj: '45.723.174/0001-10', email: 'a@x.com', telefone: '11987654321',
  cidade: 'Sao Paulo', uf: 'SP', ativo: true, membrosAtivos: 4, administradoresAtivos: 1, projetosAtivos: 2, ultimoApontamento: '2026-09-14',
};
const orgSuspensa: OrganizacaoPlataforma = { ...orgAtiva, id: 'o2', nome: 'Org B', ativo: false, ultimoApontamento: null };

function renderizar() {
  return render(
    <ToastProvider>
      <MemoryRouter>
        <Plataforma />
      </MemoryRouter>
    </ToastProvider>,
  );
}

describe('Plataforma', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(plataformaService.listarOrganizacoes).mockResolvedValue([orgAtiva, orgSuspensa]);
  });

  it('should list organizations with usage numbers and status', async () => {
    renderizar();

    const linhaA = (await screen.findByText('Org A')).closest('tr')!;
    expect(within(linhaA).getByText('Ativa')).toBeInTheDocument();
    expect(within(linhaA).getByText('14/09/2026')).toBeInTheDocument();
    expect(within(screen.getByText('Org B').closest('tr')!).getByText('Suspensa')).toBeInTheDocument();
    expect(screen.getByText('Sem apontamentos')).toBeInTheDocument();
    expect(screen.getByText(/2 organizações · 1 suspensa/)).toBeInTheDocument();
    expect(plataformaService.listarOrganizacoes).toHaveBeenCalledWith({ busca: undefined, ativo: undefined });
  });

  it('should suspend an organization only after confirming the consequences', async () => {
    vi.mocked(plataformaService.suspender).mockResolvedValue({ ...orgAtiva, ativo: false });

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Suspender Org A' }));

    const dialogo = screen.getByRole('dialog');
    expect(dialogo).toHaveTextContent('perdem o acesso');
    expect(plataformaService.suspender).not.toHaveBeenCalled();

    await userEvent.click(within(dialogo).getByRole('button', { name: 'Suspender' }));

    expect(plataformaService.suspender).toHaveBeenCalledWith('o1');
    expect(await screen.findByText('Org A foi suspensa.')).toBeInTheDocument();
    expect(plataformaService.listarOrganizacoes).toHaveBeenCalledTimes(2);
  });

  it('should reactivate a suspended organization', async () => {
    vi.mocked(plataformaService.reativar).mockResolvedValue({ ...orgSuspensa, ativo: true });

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Reativar Org B' }));
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Reativar' }));

    expect(plataformaService.reativar).toHaveBeenCalledWith('o2');
  });

  it('should invite the platform admin to create the first organization on an empty base', async () => {
    vi.mocked(plataformaService.listarOrganizacoes).mockResolvedValue([]);

    renderizar();

    expect(await screen.findByText('Nenhuma organização cadastrada ainda.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Criar a primeira organização' })).toHaveAttribute('href', '/organizacoes/nova');
  });

  it('should not offer the first organization shortcut when a search returns nothing', async () => {
    vi.mocked(plataformaService.listarOrganizacoes).mockResolvedValue([]);

    renderizar();
    await userEvent.type(await screen.findByRole('textbox', { name: 'Buscar' }), 'acme');

    expect(await screen.findByText('Nenhuma organização encontrada.')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Criar a primeira organização' })).not.toBeInTheDocument();
  });

  it('should show the administrators of an organization for contact', async () => {
    vi.mocked(plataformaService.obterOrganizacao).mockResolvedValue({
      organizacao: orgAtiva,
      administradores: [{ nome: 'Admin A', email: 'admin.a@x.com', ativo: true }],
    });

    renderizar();
    await userEvent.click(await screen.findByRole('button', { name: 'Administradores de Org A' }));

    const lista = await screen.findByRole('list', { name: 'Administradores de Org A' });
    expect(lista).toHaveTextContent('admin.a@x.com');
  });
});
