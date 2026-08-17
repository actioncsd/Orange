import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ProjetoForm } from './ProjetoForm';
import type { Conta } from '../../../../shared/types/Conta';
import type { Parceiro } from '../../../../shared/types/Parceiro';

const contas: Conta[] = [
  { id: 'conta1', organizacaoId: 'o1', cnpj: '', nome: 'Cliente X', razaoSocial: '', endereco: '', bairro: '', cidade: '', cep: '', uf: 'SP', email: '', telefone: '', ativo: true },
];

const gerentes: Parceiro[] = [
  { id: 'gerente1', organizacaoId: 'o1', nome: 'Gerente Um', cpf: '', tipoContrato: 'CltPj8Horas', funcao: 'GerenteDeProjetos', custoHora: 100, ativo: true },
];

describe('ProjetoForm', () => {
  it('should submit the filled values', async () => {
    const onSubmit = vi.fn();
    render(<ProjetoForm contas={contas} gerentes={gerentes} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.selectOptions(screen.getByLabelText('Conta'), 'conta1');
    await userEvent.type(screen.getByLabelText('Código do Projeto'), 'P001');
    await userEvent.type(screen.getByLabelText('Nome do Projeto'), 'Projeto X');
    await userEvent.selectOptions(screen.getByLabelText('Gerente Responsável'), 'gerente1');
    await userEvent.type(screen.getByLabelText('Custo Comercial Planejado'), '1000');
    await userEvent.type(screen.getByLabelText('Valor de Venda'), '2000');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Projeto' }));

    expect(onSubmit).toHaveBeenCalledWith(
      expect.objectContaining({
        contaId: 'conta1',
        codigoProjeto: 'P001',
        nome: 'Projeto X',
        gerenteResponsavelId: 'gerente1',
        custoComercialPlanejado: 1000,
        valorVenda: 2000,
      }),
    );
  });
});
