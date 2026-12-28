import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Vinculos } from './Vinculos';
import { vinculosService } from '../../shared/services/vinculosService';
import { useAuth } from '../../shared/context/AuthContext';
import { ToastProvider } from '../../shared/context/ToastContext';
import type { Perfil } from '../../shared/types/Auth';
import type { ColaboradorDoVinculo, MatrizDeVinculos, ProjetoDoVinculo, Vinculo } from '../../shared/types/Vinculo';

vi.mock('../../shared/services/vinculosService');
vi.mock('../../shared/context/AuthContext');

const totais = { horasPlanejadas: 0, horasRealizadas: 0, saldo: 0, custoPlanejado: null };

function projeto(id: string, codigoProjeto: string, nome: string, tipoProjeto = 'Projeto Fechado'): ProjetoDoVinculo {
  return { id, codigoProjeto, nome, tipoDeProjetoId: tipoProjeto, tipoProjeto, controlaCustoEVenda: true, ...totais };
}

function colaborador(id: string, nome: string): ColaboradorDoVinculo {
  return { id, nome, funcao: 'Desenvolvedor', custoHora: null, ...totais };
}

function vinculo(parceiroId: string, projetoId: string, horasPlanejadas: number, ativo = true): Vinculo {
  return {
    id: `${parceiroId}-${projetoId}`, parceiroId, projetoId, horasPlanejadas, horasRealizadas: 0, saldo: horasPlanejadas,
    custoHoraEspecifico: null, custoHoraEfetivo: null, custoPlanejado: null, ativo,
  };
}

const alfa = projeto('a', 'PF00001', 'Projeto Alfa');
const beta = projeto('b', 'AMS00001', 'Suporte Beta', 'Sustentação');
const denilson = colaborador('d', 'Denilson');
const fausto = colaborador('f', 'Fausto');

function matriz(parcial: Partial<MatrizDeVinculos> = {}): MatrizDeVinculos {
  return {
    projetos: [alfa, beta], colaboradores: [denilson, fausto], vinculos: [vinculo('d', 'a', 100), vinculo('d', 'b', 30, false)],
    horasPlanejadasTotais: 130, horasRealizadasTotais: 0, saldoTotal: 130, pagina: 1, tamanho: 50, totalDeLinhas: 2, ...parcial,
  };
}

function renderizar(perfil: Perfil = 'Administrador') {
  vi.mocked(useAuth).mockReturnValue({
    usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: 'p9', nome: 'Ana', email: 'a@x.com', perfil },
    organizacoes: [], ehAdminPlataforma: false, isAuthenticated: true, carregando: false,
    login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao: vi.fn(),
  });

  return render(<MemoryRouter><ToastProvider><Vinculos /></ToastProvider></MemoryRouter>);
}

/** Textos das células de uma linha da tabela, sem o cabeçalho da linha. */
async function celulasDe(nome: RegExp) {
  const linha = await screen.findByRole('row', { name: nome });
  return within(linha).getAllByRole('cell').map((celula) => celula.textContent);
}

describe('Vinculos', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(vinculosService.obterMatriz).mockResolvedValue(matriz());
    vi.mocked(vinculosService.listarOpcoes).mockResolvedValue({ projetos: [alfa, beta], colaboradores: [denilson, fausto] });
  });

  it('should show planned hours, mark inactive links and keep people without links with empty cells', async () => {
    renderizar();

    expect(await celulasDe(/^Denilson/)).toEqual(['100h', '30hinativo']);
    expect(await celulasDe(/^Fausto/)).toEqual(['', '']);
    expect(vinculosService.obterMatriz).toHaveBeenCalledWith(expect.objectContaining({ visao: 'PorColaborador', pagina: 1, ativo: undefined }));
  });

  it('should list the links of each person in the mobile accordion', async () => {
    renderizar();

    const lista = await screen.findByRole('list', { name: 'Vínculos por colaborador' });
    expect(within(lista).getByText(/2 vínculos/)).toBeInTheDocument();
    expect(within(lista).getByText('Projeto Alfa')).toBeInTheDocument();
    expect(within(lista).getByText('Nenhum vínculo.')).toBeInTheDocument();
  });

  it('should put projects in the rows when switching the view', async () => {
    renderizar();
    await celulasDe(/^Denilson/);

    await userEvent.click(screen.getByRole('button', { name: 'Por projeto' }));

    expect(await celulasDe(/^PF00001/)).toEqual(['100h', '']);
    expect(vinculosService.obterMatriz).toHaveBeenLastCalledWith(expect.objectContaining({ visao: 'PorProjeto' }));
  });

  it('should send the filters to the API', async () => {
    renderizar();
    await celulasDe(/^Denilson/);

    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'b');
    await userEvent.selectOptions(screen.getByLabelText('Colaborador'), 'f');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de projeto'), 'Sustentação');
    await userEvent.selectOptions(screen.getByLabelText('Situação do vínculo'), 'ativos');
    await userEvent.type(screen.getByLabelText('Buscar colaborador'), 'fau');

    await waitFor(() => expect(vinculosService.obterMatriz).toHaveBeenLastCalledWith(expect.objectContaining({
      projetoId: 'b', parceiroId: 'f', tipoDeProjetoId: 'Sustentação', ativo: true, busca: 'fau',
    })));
    expect(await screen.findByText(/Uma célula vazia pode ter um vínculo inativo/)).toBeInTheDocument();
  });

  it('should ignore a slow response that arrives after a newer one', async () => {
    let responderAntiga: (valor: MatrizDeVinculos) => void = () => undefined;
    vi.mocked(vinculosService.obterMatriz)
      .mockReturnValueOnce(new Promise((resolve) => { responderAntiga = resolve; }))
      .mockResolvedValue(matriz({ colaboradores: [fausto] }));
    renderizar();

    await userEvent.click(screen.getByRole('button', { name: 'Por projeto' }));
    await celulasDe(/^PF00001/);
    responderAntiga(matriz({ colaboradores: [denilson] }));
    await Promise.resolve();

    expect(screen.queryByRole('columnheader', { name: /Denilson/ })).not.toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: /Fausto/ })).toBeInTheDocument();
  });

  it('should go to the next page and return to the first one when a filter changes', async () => {
    vi.mocked(vinculosService.obterMatriz).mockResolvedValue(matriz({ totalDeLinhas: 80 }));
    renderizar();

    await userEvent.click(await screen.findByRole('button', { name: 'Próxima' }));
    expect(await screen.findByText('51 a 80 de 80 colaboradores')).toBeInTheDocument();
    expect(vinculosService.obterMatriz).toHaveBeenLastCalledWith(expect.objectContaining({ pagina: 2 }));

    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'a');
    await waitFor(() => expect(vinculosService.obterMatriz).toHaveBeenLastCalledWith(expect.objectContaining({ pagina: 1, projetoId: 'a' })));
  });

  it('should ask for a filter when there are too many columns', async () => {
    const projetos = Array.from({ length: 51 }, (_, i) => projeto(`p${i}`, `PF${i}`, `Projeto ${i}`));
    vi.mocked(vinculosService.obterMatriz).mockResolvedValue(matriz({ projetos, vinculos: [] }));
    renderizar();

    expect(await screen.findByText(/São 51 projetos/)).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('should link to the project page when an administrator has no active projects', async () => {
    vi.mocked(vinculosService.obterMatriz).mockResolvedValue(matriz({ projetos: [], vinculos: [] }));
    renderizar();

    expect(await screen.findByText(/Nenhum projeto ativo ainda/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Cadastrar projeto' })).toHaveAttribute('href', '/projetos');
  });

  it('should not suggest creating a project to a manager without projects', async () => {
    vi.mocked(vinculosService.obterMatriz).mockResolvedValue(matriz({ projetos: [], vinculos: [] }));
    renderizar('Gestor');

    expect(await screen.findByText('Você não é gerente de nenhum projeto ativo.')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Cadastrar projeto' })).not.toBeInTheDocument();
  });

  it('should show the error and load again on retry', async () => {
    vi.mocked(vinculosService.obterMatriz).mockRejectedValueOnce(new Error('rede'));
    renderizar();

    expect(await screen.findByRole('alert')).toHaveTextContent('Não foi possível carregar os vínculos.');
    await userEvent.click(screen.getByRole('button', { name: 'Tentar de novo' }));

    expect(await celulasDe(/^Denilson/)).toEqual(['100h', '30hinativo']);
  });
});
