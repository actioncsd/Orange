import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AxiosError } from 'axios';
import type { AxiosResponse } from 'axios';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Projetos } from './Projetos';
import { projetosService } from '../../shared/services/projetosService';
import { contasService } from '../../shared/services/contasService';
import { equipeService } from '../../shared/services/equipeService';
import { tiposProjetoService } from '../../shared/services/tiposProjetoService';
import { useAuth } from '../../shared/context/AuthContext';
import { ToastProvider } from '../../shared/context/ToastContext';
import type { TipoDeProjeto } from '../../shared/types/Configuracao';
import type { MembroEquipe } from '../../shared/types/Equipe';
import type { Projeto, ProjetoDetalhe } from '../../shared/types/Projeto';

vi.mock('../../shared/services/projetosService');
vi.mock('../../shared/services/contasService');
vi.mock('../../shared/services/equipeService');
vi.mock('../../shared/services/tiposProjetoService');
vi.mock('../../shared/context/AuthContext');

const tipo: TipoDeProjeto = {
  id: 'pf', nome: 'Projeto Fechado', sigla: 'PF', controlaCustoEVenda: false, proximoCodigo: 'PF00001', ativo: true, possuiProjetos: false,
  gerentes: [{ tipoGerenteId: 'tg1', tipoGerenteNome: 'Gerente de Projeto', obrigatorio: true, tipoGerenteAtivo: true }],
};

const projeto: Projeto = {
  id: 'proj1', organizacaoId: 'o1', contaId: 'c1', codigoProjeto: 'PF00001', nome: 'Portal', descricao: '', gerenteResponsavelId: 'p1',
  tipoDeProjetoId: 'pf', tipoProjeto: 'Projeto Fechado', tipoProjetoSigla: 'PF', controlaCustoEVenda: false, codigoProposta: null,
  temArquivoProposta: false, custoComercialPlanejado: null, valorVenda: null, impostos: null, margemPlanejada: null, ativo: true,
};

const detalhe: ProjetoDetalhe = {
  id: 'proj1', codigoProjeto: 'PF00001', nome: 'Portal', descricao: '', tipoDeProjetoId: 'pf', tipoProjeto: 'Projeto Fechado',
  tipoProjetoSigla: 'PF', controlaCustoEVenda: false, contaId: 'c1', contaNome: 'Cliente X', gerenteResponsavelId: 'p1', gerenteNome: 'Ana',
  gerentes: [{ tipoGerenteId: 'tg1', tipoGerenteNome: 'Gerente de Projeto', parceiroId: 'p1', parceiroNome: 'Ana', obrigatorio: true }],
  codigoProposta: null, arquivoProposta: null, custoComercialPlanejado: null, valorVenda: null, impostos: null, margemPlanejada: null,
  ativo: true, podeEditarCadastro: true,
};

const gerente = { id: 'p1', nome: 'Ana', funcao: 'GerenteDeProjetos' } as MembroEquipe;

function renderizar() {
  vi.mocked(useAuth).mockReturnValue({
    usuario: { id: 'u1', organizacaoId: 'o1', parceiroId: 'p9', nome: 'Admin', email: 'a@x.com', perfil: 'Administrador' },
    organizacoes: [], ehAdminPlataforma: false, isAuthenticated: true, carregando: false,
    login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao: vi.fn(),
  });

  return render(
    <MemoryRouter>
      <ToastProvider>
        <Projetos />
      </ToastProvider>
    </MemoryRouter>,
  );
}

describe('Projetos', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(projetosService.search).mockResolvedValue([projeto]);
    vi.mocked(contasService.search).mockResolvedValue([
      { id: 'c1', organizacaoId: 'o1', cnpj: '', nome: 'Cliente X', razaoSocial: '', endereco: '', bairro: '', cidade: '', cep: '', uf: 'SP', email: '', telefone: '', ativo: true },
    ]);
    vi.mocked(equipeService.listar).mockResolvedValue([gerente]);
    vi.mocked(tiposProjetoService.listar).mockResolvedValue([tipo]);
  });

  it('should create a project with the suggested code', async () => {
    vi.mocked(projetosService.create).mockResolvedValue(projeto);
    renderizar();
    await screen.findByText('Portal');

    await userEvent.click(screen.getByRole('button', { name: 'Novo Projeto' }));
    await userEvent.selectOptions(await screen.findByLabelText('Conta'), 'c1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');
    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (PF00001)' }));
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Portal');
    await userEvent.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p1');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    await waitFor(() => expect(projetosService.create).toHaveBeenCalledWith(expect.objectContaining({
      codigoProjeto: 'PF00001', tipoDeProjetoId: 'pf', gerentes: [{ tipoGerenteId: 'tg1', parceiroId: 'p1' }],
    })));
  });

  async function cadastrarComArquivo(arquivo: File) {
    renderizar();
    await screen.findByText('Portal');

    await userEvent.click(screen.getByRole('button', { name: 'Novo Projeto' }));
    await userEvent.selectOptions(await screen.findByLabelText('Conta'), 'c1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');
    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (PF00001)' }));
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Portal');
    await userEvent.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p1');
    await userEvent.upload(screen.getByLabelText('Arquivo da proposta'), arquivo);
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));
  }

  it('should upload the proposal file after creating the project', async () => {
    vi.mocked(projetosService.create).mockResolvedValue(projeto);
    vi.mocked(projetosService.enviarProposta).mockResolvedValue({ nome: 'proposta.pdf', contentType: 'application/pdf', tamanho: 3 });
    const pdf = new File(['pdf'], 'proposta.pdf', { type: 'application/pdf' });

    await cadastrarComArquivo(pdf);

    await waitFor(() => expect(projetosService.enviarProposta).toHaveBeenCalledWith('proj1', pdf, expect.any(Function)));
    expect(vi.mocked(projetosService.create).mock.invocationCallOrder[0])
      .toBeLessThan(vi.mocked(projetosService.enviarProposta).mock.invocationCallOrder[0]);
    expect(await screen.findByText('Projeto cadastrado com sucesso.')).toBeInTheDocument();
  });

  it('should keep the created project and warn when the proposal file fails to upload', async () => {
    vi.mocked(projetosService.create).mockResolvedValue(projeto);
    vi.mocked(projetosService.enviarProposta).mockRejectedValue(new Error('rede'));

    await cadastrarComArquivo(new File(['pdf'], 'proposta.pdf', { type: 'application/pdf' }));

    expect(await screen.findByText(/Projeto cadastrado, mas o arquivo da proposta não foi gravado/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cadastrar Projeto' })).not.toBeInTheDocument();
  });

  it('should remove the proposal file when the edition removed it', async () => {
    vi.mocked(projetosService.obter).mockResolvedValue({
      ...detalhe, arquivoProposta: { nome: 'proposta.pdf', contentType: 'application/pdf', tamanho: 2048 },
    });
    vi.mocked(projetosService.update).mockResolvedValue(projeto);
    renderizar();
    await screen.findByText('Portal');

    await userEvent.click(screen.getByRole('button', { name: 'Editar Portal' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Remover proposta.pdf' }));
    await userEvent.click(screen.getByRole('button', { name: 'Salvar alterações' }));

    await waitFor(() => expect(projetosService.removerProposta).toHaveBeenCalledWith('proj1'));
    expect(projetosService.enviarProposta).not.toHaveBeenCalled();
  });

  it('should offer the next free code when the chosen one was taken meanwhile', async () => {
    vi.mocked(tiposProjetoService.listar)
      .mockResolvedValueOnce([tipo])
      .mockResolvedValue([{ ...tipo, proximoCodigo: 'PF00002' }]);
    vi.mocked(projetosService.create).mockRejectedValue(new AxiosError('Bad Request', '400', undefined, undefined, {
      status: 400, data: { errors: { CodigoProjeto: ['Já existe um projeto com este código nesta organização.'] } },
    } as AxiosResponse));
    renderizar();
    await screen.findByText('Portal');

    await userEvent.click(screen.getByRole('button', { name: 'Novo Projeto' }));
    await userEvent.selectOptions(await screen.findByLabelText('Conta'), 'c1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');
    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (PF00001)' }));
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Outro');
    await userEvent.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p1');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(await screen.findByText('Já existe um projeto com este código nesta organização.')).toBeInTheDocument();
    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('PF00001');
    expect(screen.getByRole('button', { name: 'Usar sugestão (PF00002)' })).toBeInTheDocument();
  });

  it('should open the edition with the managers loaded from the project detail', async () => {
    vi.mocked(projetosService.obter).mockResolvedValue(detalhe);
    renderizar();
    await screen.findByText('Portal');

    await userEvent.click(screen.getByRole('button', { name: 'Editar Portal' }));

    expect(await screen.findByLabelText('Gerente de Projeto *')).toHaveValue('p1');
    expect(projetosService.obter).toHaveBeenCalledWith('proj1');
    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('PF00001');
  });
});
