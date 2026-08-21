import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { UsuarioForm } from './UsuarioForm';
import type { Parceiro } from '../../../../shared/types/Parceiro';

const parceiros: Parceiro[] = [
  { id: 'p1', organizacaoId: 'o1', nome: 'Fulano', cpf: '', tipoContrato: 'CltPj8Horas', funcao: 'Desenvolvedor', custoHora: 50, ativo: true },
];

describe('UsuarioForm', () => {
  it('should require a linked parceiro for Colaborador profile', async () => {
    const onSubmit = vi.fn();
    render(<UsuarioForm parceiros={parceiros} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('Nome do usuário'), 'Fulano');
    await userEvent.type(screen.getByLabelText('Email do usuário'), 'fulano@action.com');
    await userEvent.type(screen.getByLabelText('Senha do usuário'), 'SenhaForte123');
    await userEvent.click(screen.getByRole('button', { name: 'Criar Usuário' }));

    expect(onSubmit).not.toHaveBeenCalled();

    await userEvent.selectOptions(screen.getByLabelText('Parceiro vinculado'), 'p1');
    await userEvent.click(screen.getByRole('button', { name: 'Criar Usuário' }));

    expect(onSubmit).toHaveBeenCalledWith(
      expect.objectContaining({ nome: 'Fulano', email: 'fulano@action.com', perfil: 'Colaborador', parceiroId: 'p1' }),
    );
  });

  it('should not require a parceiro for Administrador profile', async () => {
    const onSubmit = vi.fn();
    render(<UsuarioForm parceiros={parceiros} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('Nome do usuário'), 'Admin Dois');
    await userEvent.type(screen.getByLabelText('Email do usuário'), 'admin2@action.com');
    await userEvent.type(screen.getByLabelText('Senha do usuário'), 'SenhaForte123');
    await userEvent.selectOptions(screen.getByLabelText('Perfil'), 'Administrador');
    await userEvent.click(screen.getByRole('button', { name: 'Criar Usuário' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({ perfil: 'Administrador', parceiroId: null }));
  });

  it('should hide password field and disable email when editing', () => {
    const usuario = { id: 'u1', organizacaoId: 'o1', parceiroId: null, nome: 'Admin', email: 'admin@action.com', perfil: 'Administrador' as const, ativo: true };
    render(<UsuarioForm parceiros={parceiros} valoresIniciais={usuario} onSubmit={vi.fn()} onCancelar={vi.fn()} />);

    expect(screen.queryByLabelText('Senha do usuário')).not.toBeInTheDocument();
    expect(screen.getByLabelText('Email do usuário')).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Salvar alterações' })).toBeInTheDocument();
  });
});
