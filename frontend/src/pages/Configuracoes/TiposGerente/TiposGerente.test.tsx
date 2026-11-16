import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AxiosError } from 'axios';
import type { AxiosResponse } from 'axios';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { TiposGerente } from './TiposGerente';
import { tiposGerenteService } from '../../../shared/services/tiposGerenteService';
import { ToastProvider } from '../../../shared/context/ToastContext';
import type { TipoGerente } from '../../../shared/types/Configuracao';

vi.mock('../../../shared/services/tiposGerenteService');

const projeto: TipoGerente = { id: 't1', nome: 'Gerente de Projeto', ativo: true };
const tecnico: TipoGerente = { id: 't2', nome: 'Gerente Técnico', ativo: true };

function erro400(data: unknown) {
  return new AxiosError('Bad Request', '400', undefined, undefined, { status: 400, data } as AxiosResponse);
}

function renderizar() {
  return render(
    <ToastProvider>
      <TiposGerente />
    </ToastProvider>,
  );
}

describe('TiposGerente', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(tiposGerenteService.listar).mockResolvedValue([projeto, tecnico]);
  });

  it('should list the manager types with name and status', async () => {
    renderizar();

    expect(await screen.findByText('Gerente de Projeto')).toBeInTheDocument();
    expect(screen.getByText('Gerente Técnico')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Novo tipo de gerente' })).toBeInTheDocument();
    expect(tiposGerenteService.listar).toHaveBeenCalledWith({ ativo: true });
  });

  it('should show the empty state with a button to register the first type', async () => {
    vi.mocked(tiposGerenteService.listar).mockResolvedValue([]);
    renderizar();

    expect(await screen.findByText('Nenhum tipo de gerente ainda. Cadastre o primeiro.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Novo tipo de gerente' })).toBeInTheDocument();
  });

  it('should filter the list by name', async () => {
    renderizar();
    await screen.findByText('Gerente de Projeto');

    await userEvent.type(screen.getByLabelText('Buscar'), 'técn');

    expect(screen.queryByText('Gerente de Projeto')).not.toBeInTheDocument();
    expect(screen.getByText('Gerente Técnico')).toBeInTheDocument();
  });

  it('should create a type and show it in the list', async () => {
    const novo: TipoGerente = { id: 't3', nome: 'Gerente Comercial', ativo: true };
    vi.mocked(tiposGerenteService.create).mockResolvedValue(novo);
    vi.mocked(tiposGerenteService.listar).mockResolvedValueOnce([projeto]).mockResolvedValue([projeto, novo]);
    renderizar();
    await screen.findByText('Gerente de Projeto');

    await userEvent.click(screen.getByRole('button', { name: 'Novo tipo de gerente' }));
    const modal = screen.getByRole('dialog');
    await userEvent.type(within(modal).getByLabelText('Nome'), '  Gerente Comercial ');
    await userEvent.click(within(modal).getByRole('button', { name: 'Salvar' }));

    expect(tiposGerenteService.create).toHaveBeenCalledWith({ nome: 'Gerente Comercial' });
    expect(await screen.findByText('Gerente Comercial')).toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('should not save an empty name and should show the error on the field', async () => {
    renderizar();
    await screen.findByText('Gerente de Projeto');

    await userEvent.click(screen.getByRole('button', { name: 'Novo tipo de gerente' }));
    await userEvent.click(screen.getByRole('button', { name: 'Salvar' }));

    expect(screen.getByText('Nome é obrigatório.')).toBeInTheDocument();
    expect(tiposGerenteService.create).not.toHaveBeenCalled();
  });

  it('should show the duplicate name error on the field and create nothing', async () => {
    vi.mocked(tiposGerenteService.create).mockRejectedValue(
      erro400({ errors: { Nome: ['Já existe um tipo de gerente com este nome.'] } }),
    );
    renderizar();
    await screen.findByText('Gerente de Projeto');

    await userEvent.click(screen.getByRole('button', { name: 'Novo tipo de gerente' }));
    await userEvent.type(screen.getByLabelText('Nome'), 'gerente de projeto');
    await userEvent.click(screen.getByRole('button', { name: 'Salvar' }));

    expect(await screen.findByText('Já existe um tipo de gerente com este nome.')).toBeInTheDocument();
    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });

  it('should create an inactive type when the switch is off', async () => {
    const novo: TipoGerente = { id: 't3', nome: 'Gerente Comercial', ativo: true };
    vi.mocked(tiposGerenteService.create).mockResolvedValue(novo);
    vi.mocked(tiposGerenteService.inativar).mockResolvedValue({ ...novo, ativo: false });
    renderizar();
    await screen.findByText('Gerente de Projeto');

    await userEvent.click(screen.getByRole('button', { name: 'Novo tipo de gerente' }));
    await userEvent.type(screen.getByLabelText('Nome'), 'Gerente Comercial');
    await userEvent.click(screen.getByRole('switch', { name: 'Ativo' }));
    await userEvent.click(screen.getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(tiposGerenteService.inativar).toHaveBeenCalledWith('t3'));
  });

  it('should edit the name of a type', async () => {
    vi.mocked(tiposGerenteService.update).mockResolvedValue({ ...tecnico, nome: 'Gerente de TI' });
    renderizar();
    await screen.findByText('Gerente Técnico');

    await userEvent.click(screen.getByRole('button', { name: 'Editar Gerente Técnico' }));
    const campo = screen.getByLabelText('Nome');
    await userEvent.clear(campo);
    await userEvent.type(campo, 'Gerente de TI');
    await userEvent.click(screen.getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(tiposGerenteService.update).toHaveBeenCalledWith('t2', { nome: 'Gerente de TI' }));
  });

  it('should offer to inactivate when trying to delete a type that is in use', async () => {
    vi.mocked(tiposGerenteService.excluir).mockRejectedValue(
      erro400({ error: 'Este tipo de gerente está em uso e não pode ser excluído. Inative-o.' }),
    );
    vi.mocked(tiposGerenteService.inativar).mockResolvedValue({ ...projeto, ativo: false });
    renderizar();
    await screen.findByText('Gerente de Projeto');

    await userEvent.click(screen.getByRole('button', { name: 'Excluir Gerente de Projeto' }));
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Excluir' }));

    const dialogo = await screen.findByRole('dialog');
    expect(within(dialogo).getByText(/em uso e não pode ser excluído/)).toBeInTheDocument();
    expect(within(dialogo).getByRole('button', { name: 'Inativar' })).toBeInTheDocument();

    await userEvent.click(within(dialogo).getByRole('button', { name: 'Inativar' }));
    await waitFor(() => expect(tiposGerenteService.inativar).toHaveBeenCalledWith('t1'));
  });
});
