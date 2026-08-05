import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ParceiroForm } from './ParceiroForm';

describe('ParceiroForm', () => {
  it('should submit the filled values with a masked, valid CPF', async () => {
    const onSubmit = vi.fn();
    render(<ParceiroForm onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('Nome do parceiro'), 'Fulano');
    await userEvent.type(screen.getByLabelText('CPF'), '11144477735');
    await userEvent.type(screen.getByLabelText('Custo hora'), '50');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Parceiro' }));

    expect(onSubmit).toHaveBeenCalledWith(
      expect.objectContaining({ nome: 'Fulano', cpf: '111.444.777-35', custoHora: 50 }),
    );
  });

  it('should show an error and not submit when CPF is invalid', async () => {
    const onSubmit = vi.fn();
    render(<ParceiroForm onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('Nome do parceiro'), 'Fulano');
    await userEvent.type(screen.getByLabelText('CPF'), '11111111111');
    await userEvent.type(screen.getByLabelText('Custo hora'), '50');
    await userEvent.click(screen.getByRole('button', { name: 'Cadastrar Parceiro' }));

    expect(onSubmit).not.toHaveBeenCalled();
    expect(await screen.findByText('CPF inválido.')).toBeInTheDocument();
  });

  it('should call onCancelar when cancel button is clicked', async () => {
    const onCancelar = vi.fn();
    render(<ParceiroForm onSubmit={vi.fn()} onCancelar={onCancelar} />);

    await userEvent.click(screen.getByRole('button', { name: 'Cancelar' }));

    expect(onCancelar).toHaveBeenCalledOnce();
  });

  it('should prefill fields and disable CPF when editing', () => {
    const parceiro = { id: 'p1', organizacaoId: 'o1', nome: 'Fulano', cpf: '111.444.777-35', tipoContrato: 'CltPj8Horas' as const, funcao: 'Desenvolvedor' as const, custoHora: 50, ativo: true };
    render(<ParceiroForm valoresIniciais={parceiro} onSubmit={vi.fn()} onCancelar={vi.fn()} />);

    expect(screen.getByLabelText('Nome do parceiro')).toHaveValue('Fulano');
    expect(screen.getByLabelText('CPF')).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Salvar alterações' })).toBeInTheDocument();
  });
});
