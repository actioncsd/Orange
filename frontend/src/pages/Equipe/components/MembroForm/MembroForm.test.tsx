import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { MembroForm } from './MembroForm';
import type { MembroEquipe } from '../../../../shared/types/Equipe';

const membro: MembroEquipe = {
  id: 'p1', usuarioId: 'u1', nome: 'Ana Souza', email: 'ana@action.com', cpf: null, perfil: 'Colaborador', funcao: 'Desenvolvedor',
  tipoContrato: 'CltPj8Horas', custoHora: 50, ativo: true, dataEntrada: '2026-09-01T00:00:00Z', possuiAcesso: true,
};

describe('MembroForm', () => {
  it('should show the identity read-only and submit the new conditions', async () => {
    const onSubmit = vi.fn();
    render(<MembroForm membro={membro} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    expect(screen.getByText('Ana Souza')).toBeInTheDocument();
    expect(screen.getByText('ana@action.com')).toBeInTheDocument();

    await userEvent.selectOptions(screen.getByLabelText('Perfil de acesso'), 'Gestor');
    await userEvent.selectOptions(screen.getByLabelText('Função'), 'GerenteDeProjetos');
    await userEvent.clear(screen.getByLabelText('Custo hora (R$)'));
    await userEvent.type(screen.getByLabelText('Custo hora (R$)'), '120');
    expect(screen.getByText(/precisa entrar de novo/)).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Salvar alterações' }));

    expect(onSubmit).toHaveBeenCalledWith({ perfil: 'Gestor', funcao: 'GerenteDeProjetos', tipoContrato: 'CltPj8Horas', custoHora: 120 });
  });

  it('should not submit without an hourly cost', async () => {
    const onSubmit = vi.fn();
    render(<MembroForm membro={membro} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.clear(screen.getByLabelText('Custo hora (R$)'));
    await userEvent.click(screen.getByRole('button', { name: 'Salvar alterações' }));

    expect(screen.getByRole('alert')).toHaveTextContent('custo hora');
    expect(onSubmit).not.toHaveBeenCalled();
  });
});
