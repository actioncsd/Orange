import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ProjetoForm } from './ProjetoForm';
import { projetosService } from '../../../../shared/services/projetosService';
import type { Conta } from '../../../../shared/types/Conta';
import type { TipoDeProjeto } from '../../../../shared/types/Configuracao';
import type { ProjetoDetalhe } from '../../../../shared/types/Projeto';

const contas: Conta[] = [
  { id: 'conta1', organizacaoId: 'o1', cnpj: '', nome: 'Cliente X', razaoSocial: '', endereco: '', bairro: '', cidade: '', cep: '', uf: 'SP', email: '', telefone: '', ativo: true },
];

const gerentes = [{ id: 'p1', nome: 'Ana' }, { id: 'p2', nome: 'Bruno' }];

const projetoFechado: TipoDeProjeto = {
  id: 'pf', nome: 'Projeto Fechado', sigla: 'PF', controlaCustoEVenda: true, proximoCodigo: 'PF00001', ativo: true, possuiProjetos: false,
  gerentes: [
    { tipoGerenteId: 'tg1', tipoGerenteNome: 'Gerente de Projeto', obrigatorio: true, tipoGerenteAtivo: true },
    { tipoGerenteId: 'tg2', tipoGerenteNome: 'Gerente Técnico', obrigatorio: false, tipoGerenteAtivo: true },
  ],
};
const ams: TipoDeProjeto = {
  id: 'ams', nome: 'Sustentação', sigla: 'AMS', controlaCustoEVenda: false, proximoCodigo: 'AMS00004', ativo: true, possuiProjetos: true,
  gerentes: [{ tipoGerenteId: 'tg1', tipoGerenteNome: 'Gerente de Projeto', obrigatorio: true, tipoGerenteAtivo: true }],
};
const inativo: TipoDeProjeto = { ...ams, id: 'velho', nome: 'Tipo Antigo', sigla: 'TA', proximoCodigo: 'TA00001', ativo: false };

const existente: ProjetoDetalhe = {
  id: 'proj1', codigoProjeto: 'AMS00002', nome: 'Portal', descricao: 'Sustentação do portal', tipoDeProjetoId: 'ams',
  tipoProjeto: 'Sustentação', tipoProjetoSigla: 'AMS', controlaCustoEVenda: false, contaId: 'conta1', contaNome: 'Cliente X',
  gerenteResponsavelId: 'p2', gerenteNome: 'Bruno',
  gerentes: [{ tipoGerenteId: 'tg1', tipoGerenteNome: 'Gerente de Projeto', parceiroId: 'p2', parceiroNome: 'Bruno', obrigatorio: true }],
  codigoProposta: 'PROP-7', arquivoProposta: null, custoComercialPlanejado: null, valorVenda: null, impostos: null, margemPlanejada: null,
  ativo: true, podeEditarCadastro: true,
};

function renderizar(props: Partial<Parameters<typeof ProjetoForm>[0]> = {}) {
  const onSubmit = vi.fn();
  const resultado = render(
    <MemoryRouter>
      <ProjetoForm contas={contas} gerentes={gerentes} tipos={[projetoFechado, ams, inativo]} onSubmit={onSubmit} onCancelar={vi.fn()} {...props} />
    </MemoryRouter>,
  );
  return { ...resultado, onSubmit };
}

describe('ProjetoForm', () => {
  it('should list only active types, show the manager fields of the chosen type and fill the code only through the suggestion button', async () => {
    renderizar();

    const tipo = screen.getByLabelText('Tipo de Projeto');
    expect(screen.queryByRole('option', { name: /Tipo Antigo/ })).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/Gerente de Projeto/)).not.toBeInTheDocument();

    await userEvent.selectOptions(tipo, 'pf');

    // A sugestão é oferecida, mas não preenche o campo sozinha.
    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('');
    expect(screen.getByText(/Você pode digitar outro código/)).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (PF00001)' }));
    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('PF00001');
    expect(screen.getByLabelText('Gerente de Projeto *')).toBeInTheDocument();
    expect(screen.getByLabelText('Gerente Técnico')).toBeInTheDocument();
    expect(screen.getByLabelText('Custo Comercial Planejado')).toBeInTheDocument();
  });

  it('should submit the project with one manager per type and the cost values', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');
    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (PF00001)' }));
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Projeto X');
    await userEvent.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p1');
    // O mesmo membro pode ocupar mais de um tipo de gerente.
    await userEvent.selectOptions(screen.getByLabelText('Gerente Técnico'), 'p1');
    await userEvent.type(screen.getByLabelText('Custo Comercial Planejado'), '1000');
    await userEvent.type(screen.getByLabelText('Valor de Venda'), '2000');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(onSubmit).toHaveBeenCalledWith({
      contaId: 'conta1',
      codigoProjeto: 'PF00001',
      nome: 'Projeto X',
      descricao: '',
      tipoDeProjetoId: 'pf',
      codigoProposta: null,
      custoComercialPlanejado: 1000,
      valorVenda: 2000,
      gerentes: [{ tipoGerenteId: 'tg1', parceiroId: 'p1' }, { tipoGerenteId: 'tg2', parceiroId: 'p1' }],
    }, {});
  });

  it('should hide and send no cost values when the type does not control them, skipping empty optional managers', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'ams');
    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (AMS00004)' }));
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Suporte');
    await userEvent.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p2');

    expect(screen.queryByLabelText('Custo Comercial Planejado')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      codigoProjeto: 'AMS00004', custoComercialPlanejado: null, valorVenda: null, gerentes: [{ tipoGerenteId: 'tg1', parceiroId: 'p2' }],
    }), {});
  });

  it('should show the error on the field of a required manager that was not informed', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'ams');
    await userEvent.type(screen.getByLabelText('Código do Projeto'), 'SUP-01');
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Suporte');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    const campo = screen.getByLabelText('Gerente de Projeto *');
    expect(screen.getByText('Informe o gerente do tipo Gerente de Projeto.')).toBeInTheDocument();
    expect(campo).toHaveAttribute('aria-invalid', 'true');
    expect(campo).toHaveFocus();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('should require account, type and name, and validate the code format', async () => {
    const { onSubmit } = renderizar();

    await userEvent.type(screen.getByLabelText('Código do Projeto'), 'PF 01!');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(screen.getByText('Selecione a conta.')).toBeInTheDocument();
    expect(screen.getByText('Selecione o tipo de projeto.')).toBeInTheDocument();
    expect(screen.getByText('Código deve ter até 20 caracteres, apenas letras, números e hífen.')).toBeInTheDocument();
    expect(screen.getByText('Nome é obrigatório.')).toBeInTheDocument();
    expect(screen.getByLabelText('Conta')).toHaveFocus();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('should never change the typed code when switching types, only offer the suggestion of the chosen type', async () => {
    renderizar();
    const tipo = screen.getByLabelText('Tipo de Projeto');
    const codigo = screen.getByLabelText('Código do Projeto');

    await userEvent.type(codigo, 'ALFA-2026');
    await userEvent.selectOptions(tipo, 'pf');
    expect(codigo).toHaveValue('ALFA-2026');
    expect(screen.getByRole('button', { name: 'Usar sugestão (PF00001)' })).toBeInTheDocument();

    await userEvent.selectOptions(tipo, 'ams');
    expect(codigo).toHaveValue('ALFA-2026');
    expect(screen.queryByRole('button', { name: 'Usar sugestão (PF00001)' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Usar sugestão (AMS00004)' })).toBeInTheDocument();
  });

  it('should submit a free code that does not follow the type pattern', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'ams');
    await userEvent.type(screen.getByLabelText('Código do Projeto'), 'ALFA-2026');
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Suporte');
    await userEvent.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p2');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({ codigoProjeto: 'ALFA-2026' }), {});
  });

  it('should require the code even when the type offers a suggestion', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'ams');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(screen.getByText('Código é obrigatório.')).toBeInTheDocument();
    expect(screen.getByLabelText('Código do Projeto')).toHaveFocus();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('should not offer a suggestion before a type is chosen', () => {
    renderizar();

    expect(screen.queryByRole('button', { name: /Usar sugestão/ })).not.toBeInTheDocument();
  });

  it('should show the server error on the code field', async () => {
    renderizar({ errosServidor: { codigoProjeto: 'Já existe um projeto com este código nesta organização.' } });

    expect(screen.getByText('Já existe um projeto com este código nesta organização.')).toBeInTheDocument();
    expect(screen.getByLabelText('Código do Projeto')).toHaveAttribute('aria-invalid', 'true');
  });

  it('should keep the typed code and offer the next free suggestion when the code was taken', async () => {
    const { rerender, onSubmit } = renderizar();
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');
    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (PF00001)' }));

    rerender(
      <MemoryRouter>
        <ProjetoForm
          contas={contas} gerentes={gerentes} onSubmit={onSubmit} onCancelar={vi.fn()}
          tipos={[{ ...projetoFechado, proximoCodigo: 'PF00002' }, ams]}
          errosServidor={{ codigoProjeto: 'Já existe um projeto com este código nesta organização.' }}
        />
      </MemoryRouter>,
    );

    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('PF00001');
    expect(screen.getByText('Já existe um projeto com este código nesta organização.')).toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: 'Usar sugestão (PF00002)' }));
    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('PF00002');
  });

  it('should warn and block saving when the organization has no active project type', () => {
    renderizar({ tipos: [inativo] });

    expect(screen.getByRole('alert')).toHaveTextContent('Cadastre ao menos um Tipo de Projeto em Configurações');
    expect(screen.getByRole('link', { name: 'Configurações' })).toHaveAttribute('href', '/configuracoes/tipos-projeto');
    expect(screen.getByRole('button', { name: 'Cadastrar Projeto' })).toBeDisabled();
  });

  it('should open an existing project with its type and managers, keeping the saved code when the type changes', async () => {
    const { onSubmit } = renderizar({ projeto: existente, tipos: [projetoFechado, { ...ams, ativo: false }] });

    expect(screen.getByLabelText('Tipo de Projeto')).toHaveValue('ams');
    expect(screen.getByRole('option', { name: 'Sustentação (inativo)' })).toBeInTheDocument();
    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('AMS00002');
    expect(screen.getByLabelText('Gerente de Projeto *')).toHaveValue('p2');
    expect(screen.getByLabelText('Conta')).toBeDisabled();

    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');
    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('AMS00002');
    expect(screen.getByLabelText('Gerente de Projeto *')).toHaveValue('p2');

    await userEvent.type(screen.getByLabelText('Custo Comercial Planejado'), '500');
    await userEvent.type(screen.getByLabelText('Valor de Venda'), '900');
    await userEvent.click(screen.getByRole('button', { name: 'Salvar alterações' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      codigoProjeto: 'AMS00002', tipoDeProjetoId: 'pf', codigoProposta: 'PROP-7',
      gerentes: [{ tipoGerenteId: 'tg1', parceiroId: 'p2' }],
    }), {});
  });

  it('should keep the current manager as a marked option when no longer eligible, apart from an eligible namesake', () => {
    renderizar({ projeto: existente, gerentes: [{ id: 'p1', nome: 'Ana' }, { id: 'p3', nome: 'Bruno' }] });

    expect(screen.getByLabelText('Gerente de Projeto *')).toHaveValue('p2');
    expect(screen.getByRole('option', { name: 'Bruno (atual, inativo ou sem função de gerente)' })).toHaveValue('p2');
    expect(screen.getByRole('option', { name: 'Bruno' })).toHaveValue('p3');
  });

  it('should not mark the current manager when still eligible', () => {
    renderizar({ projeto: existente });

    expect(screen.getByRole('option', { name: 'Bruno' })).toHaveValue('p2');
    expect(screen.queryByRole('option', { name: /atual, inativo/ })).not.toBeInTheDocument();
  });
});

const MB = 1024 * 1024;

/** Arquivo com o tamanho informado, sem alocar o conteúdo de verdade. */
function arquivoDe(nome: string, tamanho: number, tipo = 'application/pdf'): File {
  const arquivo = new File(['x'], nome, { type: tipo });
  Object.defineProperty(arquivo, 'size', { value: tamanho });
  return arquivo;
}

const comArquivo: ProjetoDetalhe = {
  ...existente,
  arquivoProposta: { nome: 'proposta-alfa.pdf', contentType: 'application/pdf', tamanho: 2.1 * MB },
};

describe('ProjetoForm — proposta', () => {
  // O usuário escolhe pelo diálogo do sistema; sem filtrar pelo "accept" para testar a validação do formulário.
  const usuario = userEvent.setup({ applyAccept: false });

  beforeEach(() => {
    URL.createObjectURL = vi.fn(() => 'blob:proposta');
    URL.revokeObjectURL = vi.fn();
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('should attach a 2 MB PDF while editing, show its name and size, and send it on save', async () => {
    const { onSubmit } = renderizar({ projeto: existente });
    const pdf = arquivoDe('proposta-alfa.pdf', 2 * MB);

    await usuario.upload(screen.getByLabelText('Arquivo da proposta'), pdf);

    expect(screen.getByText(/proposta-alfa\.pdf · 2 MB/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Baixar proposta-alfa.pdf' })).toBeInTheDocument();

    await usuario.click(screen.getByRole('button', { name: 'Salvar alterações' }));
    expect(onSubmit).toHaveBeenCalledWith(expect.anything(), { arquivo: pdf });
  });

  it.each([
    ['larger than 10 MB', arquivoDe('grande.pdf', 15 * MB), 'O arquivo deve ter no máximo 10 MB.'],
    ['in a format that is not accepted', arquivoDe('script.exe', MB, 'application/octet-stream'), 'Formato não aceito. Envie PDF, DOC, DOCX, XLS ou XLSX.'],
  ])('should show the error and keep nothing when the file is %s', async (_caso, arquivo, mensagem) => {
    const { onSubmit } = renderizar({ projeto: existente });

    await usuario.upload(screen.getByLabelText('Arquivo da proposta'), arquivo);

    expect(screen.getByText(mensagem)).toBeInTheDocument();
    expect(screen.queryByText(new RegExp(arquivo.name))).not.toBeInTheDocument();

    await usuario.click(screen.getByRole('button', { name: 'Salvar alterações' }));
    expect(onSubmit).toHaveBeenCalledWith(expect.anything(), {});
  });

  it('should accept Office files', async () => {
    renderizar({ projeto: existente });

    await usuario.upload(screen.getByLabelText('Arquivo da proposta'), arquivoDe('escopo.xlsx', 300 * 1024));

    expect(screen.getByText(/escopo\.xlsx · 300 KB/)).toBeInTheDocument();
  });

  it('should keep only the new file when the attachment is replaced', async () => {
    const { onSubmit } = renderizar({ projeto: comArquivo });
    expect(screen.getByText(/proposta-alfa\.pdf · 2,1 MB/)).toBeInTheDocument();

    const novo = arquivoDe('proposta-v2.docx', MB);
    await usuario.upload(screen.getByLabelText('Arquivo da proposta'), novo);

    expect(screen.getByText(/proposta-v2\.docx · 1 MB/)).toBeInTheDocument();
    expect(screen.queryByText(/proposta-alfa\.pdf/)).not.toBeInTheDocument();

    await usuario.click(screen.getByRole('button', { name: 'Salvar alterações' }));
    expect(onSubmit).toHaveBeenCalledWith(expect.anything(), { arquivo: novo });
  });

  it('should remove the saved attachment on save', async () => {
    const { onSubmit } = renderizar({ projeto: comArquivo });

    await usuario.click(screen.getByRole('button', { name: 'Remover proposta-alfa.pdf' }));

    expect(screen.queryByText(/proposta-alfa\.pdf/)).not.toBeInTheDocument();
    expect(screen.getByText('O arquivo atual será removido ao salvar.')).toBeInTheDocument();

    await usuario.click(screen.getByRole('button', { name: 'Salvar alterações' }));
    expect(onSubmit).toHaveBeenCalledWith(expect.anything(), { remover: true });
  });

  it('should download the saved attachment', async () => {
    const conteudo = new Blob(['pdf']);
    vi.spyOn(projetosService, 'baixarProposta').mockResolvedValue(conteudo);
    renderizar({ projeto: comArquivo });

    await usuario.click(screen.getByRole('button', { name: 'Baixar proposta-alfa.pdf' }));

    expect(projetosService.baixarProposta).toHaveBeenCalledWith('proj1');
    expect(URL.createObjectURL).toHaveBeenCalledWith(conteudo);
  });

  it('should save only the proposal code, without an attachment', async () => {
    const { onSubmit } = renderizar();

    await usuario.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await usuario.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'ams');
    await usuario.type(screen.getByLabelText('Código do Projeto'), 'SUP-01');
    await usuario.type(screen.getByLabelText('Nome do Projeto'), 'Suporte');
    await usuario.type(screen.getByLabelText('Código da proposta'), ' PROP-0045 ');
    await usuario.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p2');
    await usuario.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({ codigoProposta: 'PROP-0045' }), {});
  });

  it('should show the upload progress', () => {
    renderizar({ projeto: existente, progressoProposta: 40, salvando: true });

    expect(screen.getByRole('progressbar', { name: 'Envio da proposta' })).toHaveAttribute('aria-valuenow', '40');
  });
});
