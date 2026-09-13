import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ApontamentoForm } from './ApontamentoForm';
import type { Parceiro } from '../../../../shared/types/Parceiro';
import type { Projeto } from '../../../../shared/types/Projeto';

const parceiros: Parceiro[] = [
  { id: 'p1', organizacaoId: 'o1', nome: 'Fulano', cpf: '111.111.111-11', tipoContrato: 'CltPj8Horas', funcao: 'Desenvolvedor', custoHora: 50, ativo: true },
];

const projetos: Projeto[] = [
  {
    id: 'proj1',
    organizacaoId: 'o1',
    contaId: 'c1',
    codigoProjeto: 'P001',
    nome: 'Projeto X',
    descricao: '',
    gerenteResponsavelId: 'g1',
    tipoProjeto: 'Ams',
    custoComercialPlanejado: 1000,
    valorVenda: 2000,
    impostos: 100,
    margemPlanejada: 900,
    ativo: true,
  },
];

describe('ApontamentoForm', () => {
  it('should submit the filled values', async () => {
    const onSubmit = vi.fn();
    render(<ApontamentoForm parceiros={parceiros} projetos={projetos} onSubmit={onSubmit} />);

    await userEvent.selectOptions(screen.getByLabelText('Consultor'), 'p1');
    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'proj1');
    await userEvent.type(screen.getByLabelText('Descrição da atividade'), 'Levantamento de requisitos');
    await userEvent.type(screen.getByLabelText('Horas alocadas'), '02:15');
    expect(screen.getByLabelText('Horas em decimal')).toHaveValue(2.25);
    await userEvent.click(screen.getByRole('button', { name: 'Apontar' }));

    expect(onSubmit).toHaveBeenCalledWith(
      expect.objectContaining({
        parceiroId: 'p1',
        projetoId: 'proj1',
        descricaoAtividade: 'Levantamento de requisitos',
        horasAlocadas: 2.25,
      }),
    );
  });

  it('should not submit when required fields are empty', async () => {
    const onSubmit = vi.fn();
    render(<ApontamentoForm parceiros={parceiros} projetos={projetos} onSubmit={onSubmit} />);

    await userEvent.click(screen.getByRole('button', { name: 'Apontar' }));

    expect(onSubmit).not.toHaveBeenCalled();
  });
});
