import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ApontamentoForm } from './ApontamentoForm';
import type { MeuProjeto } from '../../../../shared/types/MinhaArea';

const projetos: MeuProjeto[] = [
  { organizacaoId: 'o1', organizacaoNome: 'Org A', projetoId: 'proj1', codigoProjeto: 'P001', projetoNome: 'Projeto X', horasPlanejadas: 100, horasApontadas: 10, podeApontar: true },
  { organizacaoId: 'o2', organizacaoNome: 'Org B', projetoId: 'proj2', codigoProjeto: 'P002', projetoNome: 'Projeto Y', horasPlanejadas: 50, horasApontadas: 0, podeApontar: true },
  { organizacaoId: 'o3', organizacaoNome: 'Org C', projetoId: 'proj3', codigoProjeto: 'P003', projetoNome: 'Projeto Admin', horasPlanejadas: 10, horasApontadas: 0, podeApontar: false },
];

describe('ApontamentoForm', () => {
  it('should group projects by organization and hide the ones the user cannot log hours on', () => {
    render(<ApontamentoForm projetos={projetos} onSubmit={vi.fn()} />);

    const select = screen.getByLabelText('Projeto');
    expect(within(select).getByRole('group', { name: 'Org A' })).toBeInTheDocument();
    expect(within(select).getByRole('group', { name: 'Org B' })).toBeInTheDocument();
    expect(within(select).queryByRole('option', { name: /Projeto Admin/ })).not.toBeInTheDocument();
  });

  it('should submit the project and values without asking for a partner', async () => {
    const onSubmit = vi.fn();
    render(<ApontamentoForm projetos={projetos} onSubmit={onSubmit} />);

    expect(screen.queryByLabelText('Consultor')).not.toBeInTheDocument();
    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'proj2');
    await userEvent.type(screen.getByLabelText('Descrição da atividade'), 'Levantamento de requisitos');
    await userEvent.type(screen.getByLabelText('Horas alocadas'), '02:15');
    expect(screen.getByLabelText('Horas em decimal')).toHaveValue(2.25);
    await userEvent.click(screen.getByRole('button', { name: 'Apontar' }));

    expect(onSubmit).toHaveBeenCalledWith(
      expect.objectContaining({ projetoId: 'proj2', descricaoAtividade: 'Levantamento de requisitos', horasAlocadas: 2.25 }),
    );
    expect(onSubmit.mock.calls[0][0]).not.toHaveProperty('parceiroId');
  });

  it('should warn about the daily load of the organization of the selected project', async () => {
    const resumos = [
      { organizacaoId: 'o1', organizacaoNome: 'Org A', horasTotais: 8, horasContratadas: 8, completo: true, mensagem: null },
      { organizacaoId: 'o2', organizacaoNome: 'Org B', horasTotais: 2, horasContratadas: 6, completo: false, mensagem: 'Completar 6 horas diárias' },
    ];
    render(<ApontamentoForm projetos={projetos} resumosDaData={resumos} onSubmit={vi.fn()} />);

    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'proj1');
    expect(screen.queryByText(/Completar/)).not.toBeInTheDocument();

    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'proj2');
    expect(screen.getByText('Org B: Completar 6 horas diárias')).toBeInTheDocument();
  });

  it('should not submit when required fields are empty', async () => {
    const onSubmit = vi.fn();
    render(<ApontamentoForm projetos={projetos} onSubmit={onSubmit} />);

    await userEvent.click(screen.getByRole('button', { name: 'Apontar' }));

    expect(onSubmit).not.toHaveBeenCalled();
  });
});
