import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { ProjetoForm } from './ProjetoForm';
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
  it('should list only active types and fill the suggested code and the manager fields of the chosen type', async () => {
    renderizar();

    const tipo = screen.getByLabelText('Tipo de Projeto');
    expect(screen.queryByRole('option', { name: /Tipo Antigo/ })).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/Gerente de Projeto/)).not.toBeInTheDocument();

    await userEvent.selectOptions(tipo, 'pf');

    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('PF00001');
    expect(screen.getByText('Sugerido pelo tipo. Você pode editar.')).toBeInTheDocument();
    expect(screen.getByLabelText('Gerente de Projeto *')).toBeInTheDocument();
    expect(screen.getByLabelText('Gerente Técnico')).toBeInTheDocument();
    expect(screen.getByLabelText('Custo Comercial Planejado')).toBeInTheDocument();
  });

  it('should submit the project with one manager per type and the cost values', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');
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
    });
  });

  it('should hide and send no cost values when the type does not control them, skipping empty optional managers', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'ams');
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Suporte');
    await userEvent.selectOptions(screen.getByLabelText('Gerente de Projeto *'), 'p2');

    expect(screen.queryByLabelText('Custo Comercial Planejado')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      codigoProjeto: 'AMS00004', custoComercialPlanejado: null, valorVenda: null, gerentes: [{ tipoGerenteId: 'tg1', parceiroId: 'p2' }],
    }));
  });

  it('should show the error on the field of a required manager that was not informed', async () => {
    const { onSubmit } = renderizar();

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'ams');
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

  it('should keep a manually edited code when switching types, and follow the suggestion otherwise', async () => {
    renderizar();
    const tipo = screen.getByLabelText('Tipo de Projeto');
    const codigo = screen.getByLabelText('Código do Projeto');

    await userEvent.selectOptions(tipo, 'pf');
    await userEvent.selectOptions(tipo, 'ams');
    expect(codigo).toHaveValue('AMS00004');

    await userEvent.clear(codigo);
    await userEvent.type(codigo, 'MEU-01');
    await userEvent.selectOptions(tipo, 'pf');
    expect(codigo).toHaveValue('MEU-01');
  });

  it('should show the server error on the code field', async () => {
    renderizar({ errosServidor: { codigoProjeto: 'Já existe um projeto com este código nesta organização.' } });

    expect(screen.getByText('Já existe um projeto com este código nesta organização.')).toBeInTheDocument();
    expect(screen.getByLabelText('Código do Projeto')).toHaveAttribute('aria-invalid', 'true');
  });

  it('should replace a suggestion taken by another project with the next free code', async () => {
    const { rerender, onSubmit } = renderizar();
    await userEvent.selectOptions(screen.getByLabelText('Tipo de Projeto'), 'pf');

    rerender(
      <MemoryRouter>
        <ProjetoForm
          contas={contas} gerentes={gerentes} onSubmit={onSubmit} onCancelar={vi.fn()}
          tipos={[{ ...projetoFechado, proximoCodigo: 'PF00002' }, ams]}
          errosServidor={{ codigoProjeto: 'Já existe um projeto com este código nesta organização.' }}
        />
      </MemoryRouter>,
    );

    expect(screen.getByLabelText('Código do Projeto')).toHaveValue('PF00002');
    expect(screen.getByText('O código PF00001 já foi usado. Sugerimos PF00002.')).toBeInTheDocument();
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
    }));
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
