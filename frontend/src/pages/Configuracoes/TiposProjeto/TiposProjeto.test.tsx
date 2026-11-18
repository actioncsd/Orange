import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AxiosError } from 'axios';
import type { AxiosResponse } from 'axios';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { TiposProjeto } from './TiposProjeto';
import { tiposProjetoService } from '../../../shared/services/tiposProjetoService';
import { tiposGerenteService } from '../../../shared/services/tiposGerenteService';
import { ToastProvider } from '../../../shared/context/ToastContext';
import type { TipoDeProjeto, TipoGerente } from '../../../shared/types/Configuracao';

vi.mock('../../../shared/services/tiposProjetoService');
vi.mock('../../../shared/services/tiposGerenteService');

const gerenteProjeto: TipoGerente = { id: 'g1', nome: 'Gerente de Projeto', ativo: true };
const gerenteTecnico: TipoGerente = { id: 'g2', nome: 'Gerente Técnico', ativo: true };
const gerenteComercial: TipoGerente = { id: 'g3', nome: 'Gerente Comercial', ativo: false };

const projetoFechado: TipoDeProjeto = {
  id: 't1', nome: 'Projeto Fechado', sigla: 'PF', controlaCustoEVenda: true, proximoCodigo: 'PF00003', ativo: true, possuiProjetos: true,
  gerentes: [
    { tipoGerenteId: 'g1', tipoGerenteNome: 'Gerente de Projeto', obrigatorio: true, tipoGerenteAtivo: true },
    { tipoGerenteId: 'g2', tipoGerenteNome: 'Gerente Técnico', obrigatorio: false, tipoGerenteAtivo: true },
  ],
};
const ams: TipoDeProjeto = {
  id: 't2', nome: 'Sustentação', sigla: 'AMS', controlaCustoEVenda: false, proximoCodigo: 'AMS00001', ativo: true, possuiProjetos: false,
  gerentes: [{ tipoGerenteId: 'g1', tipoGerenteNome: 'Gerente de Projeto', obrigatorio: true, tipoGerenteAtivo: true }],
};

function erro400(data: unknown) {
  return new AxiosError('Bad Request', '400', undefined, undefined, { status: 400, data } as AxiosResponse);
}

function renderizar() {
  return render(
    <MemoryRouter>
      <ToastProvider>
        <TiposProjeto />
      </ToastProvider>
    </MemoryRouter>,
  );
}

async function abrirNovo() {
  await userEvent.click(screen.getByRole('button', { name: 'Novo tipo de projeto' }));
  return screen.findByRole('dialog');
}

describe('TiposProjeto', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(tiposProjetoService.listar).mockResolvedValue([projetoFechado, ams]);
    vi.mocked(tiposGerenteService.listar).mockResolvedValue([gerenteProjeto, gerenteTecnico, gerenteComercial]);
  });

  it('should list name, acronym, next code, managers and status', async () => {
    renderizar();

    expect(await screen.findByText('Projeto Fechado')).toBeInTheDocument();
    expect(screen.getByText('PF00003')).toBeInTheDocument();
    expect(screen.getByText('Gerente de Projeto*, Gerente Técnico')).toBeInTheDocument();
    expect(screen.getByText('AMS00001')).toBeInTheDocument();
    expect(tiposProjetoService.listar).toHaveBeenCalledWith({ ativo: true });
  });

  it('should show the empty state with a button to register the first type', async () => {
    vi.mocked(tiposProjetoService.listar).mockResolvedValue([]);
    renderizar();

    expect(await screen.findByText('Nenhum tipo de projeto ainda. Cadastre o primeiro.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Novo tipo de projeto' })).toBeInTheDocument();
  });

  it('should create a type with an uppercase acronym and show the code preview', async () => {
    const novo: TipoDeProjeto = { ...ams, id: 't3', nome: 'Time e Material', sigla: 'TM', proximoCodigo: 'TM00001' };
    vi.mocked(tiposProjetoService.create).mockResolvedValue(novo);
    renderizar();
    await screen.findByText('Projeto Fechado');

    const modal = await abrirNovo();
    expect(within(modal).getByText('—')).toBeInTheDocument();

    await userEvent.type(within(modal).getByLabelText('Nome'), 'Time e Material');
    await userEvent.type(within(modal).getByLabelText('Sigla (2 a 4 letras)'), 'tm');
    expect(within(modal).getByText('TM00001')).toBeInTheDocument();

    await userEvent.click(within(modal).getByRole('checkbox', { name: 'Gerente de Projeto' }));
    await userEvent.click(within(modal).getByRole('checkbox', { name: 'Obrigatório para Gerente de Projeto' }));
    await userEvent.click(within(modal).getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(tiposProjetoService.create).toHaveBeenCalledWith({
      nome: 'Time e Material',
      sigla: 'TM',
      controlaCustoEVenda: false,
      gerentes: [{ tipoGerenteId: 'g1', obrigatorio: true }],
    }));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  it('should keep only letters in the acronym', async () => {
    renderizar();
    await screen.findByText('Projeto Fechado');

    const modal = await abrirNovo();
    const sigla = within(modal).getByLabelText('Sigla (2 a 4 letras)');
    await userEvent.type(sigla, 'p2f-x9y1z');

    expect(sigla).toHaveValue('PFXY');
  });

  it('should require at least one manager type and not save', async () => {
    renderizar();
    await screen.findByText('Projeto Fechado');

    const modal = await abrirNovo();
    await userEvent.type(within(modal).getByLabelText('Nome'), 'Suporte');
    await userEvent.type(within(modal).getByLabelText('Sigla (2 a 4 letras)'), 'SU');
    await userEvent.click(within(modal).getByRole('button', { name: 'Salvar' }));

    expect(within(modal).getByText('Selecione ao menos um tipo de gerente.')).toBeInTheDocument();
    expect(tiposProjetoService.create).not.toHaveBeenCalled();
  });

  it('should validate name and acronym before saving', async () => {
    renderizar();
    await screen.findByText('Projeto Fechado');

    const modal = await abrirNovo();
    await userEvent.type(within(modal).getByLabelText('Sigla (2 a 4 letras)'), 'a');
    await userEvent.click(within(modal).getByRole('button', { name: 'Salvar' }));

    expect(within(modal).getByText('Nome é obrigatório.')).toBeInTheDocument();
    expect(within(modal).getByText('Sigla deve ter de 2 a 4 letras.')).toBeInTheDocument();
    expect(tiposProjetoService.create).not.toHaveBeenCalled();
  });

  it('should show the duplicate acronym error on the field', async () => {
    vi.mocked(tiposProjetoService.create).mockRejectedValue(
      erro400({ errors: { Sigla: ['Já existe um tipo de projeto com esta sigla.'] } }),
    );
    renderizar();
    await screen.findByText('Projeto Fechado');

    const modal = await abrirNovo();
    await userEvent.type(within(modal).getByLabelText('Nome'), 'Outro');
    await userEvent.type(within(modal).getByLabelText('Sigla (2 a 4 letras)'), 'PF');
    await userEvent.click(within(modal).getByRole('checkbox', { name: 'Gerente de Projeto' }));
    await userEvent.click(within(modal).getByRole('button', { name: 'Salvar' }));

    expect(await within(modal).findByText('Já existe um tipo de projeto com esta sigla.')).toBeInTheDocument();
    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });

  it('should not offer inactive manager types for new links', async () => {
    renderizar();
    await screen.findByText('Projeto Fechado');

    const modal = await abrirNovo();

    expect(within(modal).getByRole('checkbox', { name: /Gerente Comercial/ })).toBeDisabled();
    expect(within(modal).getByText('inativo, indisponível')).toBeInTheDocument();
  });

  it('should warn to register a manager type first when none exists', async () => {
    vi.mocked(tiposGerenteService.listar).mockResolvedValue([]);
    renderizar();
    await screen.findByText('Projeto Fechado');

    const modal = await abrirNovo();

    expect(within(modal).getByText(/Cadastre um tipo de gerente primeiro/)).toBeInTheDocument();
    expect(within(modal).getByRole('link', { name: 'Ir para Tipos de Gerente' })).toHaveAttribute('href', '/configuracoes/tipos-gerente');
    expect(within(modal).getByRole('button', { name: 'Salvar' })).toBeDisabled();
  });

  it('should lock the acronym with an explanation when the type already has projects', async () => {
    renderizar();
    await screen.findByText('Projeto Fechado');

    await userEvent.click(screen.getByRole('button', { name: 'Editar Projeto Fechado' }));
    const modal = await screen.findByRole('dialog');

    expect(within(modal).getByLabelText('Sigla (2 a 4 letras)')).toBeDisabled();
    expect(within(modal).getByText('A sigla não pode ser alterada porque já existem projetos deste tipo.')).toBeInTheDocument();
    expect(within(modal).getByText('PF00003')).toBeInTheDocument();
  });

  it('should allow changing the acronym when the type has no projects, keeping the sequence number', async () => {
    renderizar();
    await screen.findByText('Sustentação');

    await userEvent.click(screen.getByRole('button', { name: 'Editar Sustentação' }));
    const modal = await screen.findByRole('dialog');
    const sigla = within(modal).getByLabelText('Sigla (2 a 4 letras)');

    expect(sigla).toBeEnabled();
    await userEvent.clear(sigla);
    await userEvent.type(sigla, 'am');

    expect(within(modal).getByText('AM00001')).toBeInTheDocument();
  });

  it('should edit a type and send the changed manager links', async () => {
    vi.mocked(tiposProjetoService.update).mockResolvedValue(projetoFechado);
    renderizar();
    await screen.findByText('Projeto Fechado');

    await userEvent.click(screen.getByRole('button', { name: 'Editar Projeto Fechado' }));
    const modal = await screen.findByRole('dialog');
    await userEvent.click(within(modal).getByRole('checkbox', { name: 'Obrigatório para Gerente Técnico' }));
    await userEvent.click(within(modal).getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(tiposProjetoService.update).toHaveBeenCalledWith('t1', {
      nome: 'Projeto Fechado',
      sigla: 'PF',
      controlaCustoEVenda: true,
      gerentes: [
        { tipoGerenteId: 'g1', obrigatorio: true },
        { tipoGerenteId: 'g2', obrigatorio: true },
      ],
    }));
  });

  it('should inactivate the type when saving with the active switch off', async () => {
    vi.mocked(tiposProjetoService.update).mockResolvedValue(ams);
    vi.mocked(tiposProjetoService.inativar).mockResolvedValue({ ...ams, ativo: false });
    renderizar();
    await screen.findByText('Sustentação');

    await userEvent.click(screen.getByRole('button', { name: 'Editar Sustentação' }));
    const modal = await screen.findByRole('dialog');
    await userEvent.click(within(modal).getByRole('switch', { name: 'Ativo' }));
    await userEvent.click(within(modal).getByRole('button', { name: 'Salvar' }));

    await waitFor(() => expect(tiposProjetoService.inativar).toHaveBeenCalledWith('t2'));
  });

  it('should delete a type without projects', async () => {
    vi.mocked(tiposProjetoService.excluir).mockResolvedValue();
    renderizar();
    await screen.findByText('Sustentação');

    await userEvent.click(screen.getByRole('button', { name: 'Excluir Sustentação' }));
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Excluir' }));

    await waitFor(() => expect(tiposProjetoService.excluir).toHaveBeenCalledWith('t2'));
  });

  it('should offer to inactivate, without calling delete, when the type has projects', async () => {
    vi.mocked(tiposProjetoService.inativar).mockResolvedValue({ ...projetoFechado, ativo: false });
    renderizar();
    await screen.findByText('Projeto Fechado');

    await userEvent.click(screen.getByRole('button', { name: 'Excluir Projeto Fechado' }));

    const dialogo = await screen.findByRole('dialog');
    expect(within(dialogo).getByText(/em uso e não pode ser excluído/)).toBeInTheDocument();
    expect(tiposProjetoService.excluir).not.toHaveBeenCalled();

    await userEvent.click(within(dialogo).getByRole('button', { name: 'Inativar' }));
    await waitFor(() => expect(tiposProjetoService.inativar).toHaveBeenCalledWith('t1'));
  });

  it('should offer to inactivate when the server refuses the deletion', async () => {
    vi.mocked(tiposProjetoService.excluir).mockRejectedValue(
      erro400({ error: 'Este tipo de projeto está em uso e não pode ser excluído. Inative-o.' }),
    );
    vi.mocked(tiposProjetoService.inativar).mockResolvedValue({ ...ams, ativo: false });
    renderizar();
    await screen.findByText('Sustentação');

    await userEvent.click(screen.getByRole('button', { name: 'Excluir Sustentação' }));
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Excluir' }));

    const dialogo = await screen.findByText(/em uso e não pode ser excluído/);
    expect(dialogo).toBeInTheDocument();

    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Inativar' }));
    await waitFor(() => expect(tiposProjetoService.inativar).toHaveBeenCalledWith('t2'));
  });
});
