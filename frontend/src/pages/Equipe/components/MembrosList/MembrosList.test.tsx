import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { MembrosList } from './MembrosList';
import type { MembroEquipe } from '../../../../shared/types/Equipe';

const comAcesso: MembroEquipe = {
  id: 'p1', usuarioId: 'u1', nome: 'Ana Souza', email: 'ana@action.com', cpf: null, perfil: 'Administrador', funcao: 'Administrativo',
  tipoContrato: 'CltPj8Horas', custoHora: 0, ativo: true, dataEntrada: '2026-09-01T00:00:00Z', possuiAcesso: true,
};
const legado: MembroEquipe = {
  ...comAcesso, id: 'p2', usuarioId: null, nome: 'Carlos Legado', email: null, perfil: 'Colaborador', funcao: 'Qa', custoHora: 40, possuiAcesso: false,
};

describe('MembrosList', () => {
  it('should show an empty message when there are no members', () => {
    render(<MembrosList membros={[]} onEditar={vi.fn()} onAlternarStatus={vi.fn()} onConvidar={vi.fn()} />);

    expect(screen.getByText('Nenhum membro encontrado.')).toBeInTheDocument();
  });

  it('should offer an invite only to legacy partners without access', async () => {
    const onConvidar = vi.fn();
    render(<MembrosList membros={[comAcesso, legado]} onEditar={vi.fn()} onAlternarStatus={vi.fn()} onConvidar={onConvidar} />);

    const linhaLegado = screen.getByText('Carlos Legado').closest('tr')!;
    expect(within(linhaLegado).getByText('Sem acesso')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Convidar Ana Souza' })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: 'Convidar Carlos Legado' }));
    expect(onConvidar).toHaveBeenCalledWith(legado);
  });

  it('should not let the logged member deactivate their own access', () => {
    render(<MembrosList membros={[comAcesso, legado]} parceiroIdLogado="p1" onEditar={vi.fn()} onAlternarStatus={vi.fn()} onConvidar={vi.fn()} />);

    expect(screen.getByRole('switch', { name: 'Inativar Ana Souza' })).toBeDisabled();
    expect(screen.getByRole('switch', { name: 'Inativar Carlos Legado' })).toBeEnabled();
    expect(screen.getByText('Você')).toBeInTheDocument();
  });
});
