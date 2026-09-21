import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { AlocacaoForm } from './AlocacaoForm';
import type { AlocacaoEquipe } from '../../../../shared/types/Equipe';

const alocacao: AlocacaoEquipe = {
  id: 'a1', projetoId: 'proj1', parceiroId: 'p1', nome: 'Ana Souza', email: 'ana@action.com', funcao: 'Desenvolvedor', perfil: 'Colaborador',
  possuiAcesso: true, membroAtivo: true, quantidadeHorasParceiro: 100, custoHoraParceiro: 90, custoHoraEfetivo: 90,
  custoParceiroProjeto: 9000, horasApontadas: 12, ativo: true,
};

describe('AlocacaoForm', () => {
  it('should allocate a member available in the organization', async () => {
    const onSubmit = vi.fn();
    render(
      <AlocacaoForm disponiveis={[{ id: 'p9', nome: 'Bruno', funcao: 'Qa' }]} onSubmit={onSubmit} onCancelar={vi.fn()} />,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Alocar no projeto' }));
    expect(screen.getByRole('alert')).toHaveTextContent('Selecione quem será alocado');

    await userEvent.selectOptions(screen.getByLabelText('Pessoa'), 'p9');
    await userEvent.type(screen.getByLabelText('Horas planejadas'), '80');
    await userEvent.click(screen.getByRole('button', { name: 'Alocar no projeto' }));

    expect(onSubmit).toHaveBeenCalledWith({ parceiroId: 'p9', quantidadeHorasParceiro: 80, custoHoraParceiroEspecifico: null });
  });

  it('should point to the invite when nobody is available', () => {
    render(<AlocacaoForm disponiveis={[]} onSubmit={vi.fn()} onCancelar={vi.fn()} />);

    expect(screen.getByText(/envie um convite/)).toBeInTheDocument();
  });

  it('should edit hours and the project-specific cost of an existing allocation', async () => {
    const onSubmit = vi.fn();
    render(<AlocacaoForm alocacao={alocacao} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    expect(screen.queryByLabelText('Pessoa')).not.toBeInTheDocument();
    expect(screen.getByText('Ana Souza')).toBeInTheDocument();

    await userEvent.clear(screen.getByLabelText('Horas planejadas'));
    await userEvent.type(screen.getByLabelText('Horas planejadas'), '120');
    await userEvent.clear(screen.getByLabelText('Custo hora neste projeto (opcional)'));
    await userEvent.click(screen.getByRole('button', { name: 'Salvar alterações' }));

    expect(onSubmit).toHaveBeenCalledWith({ parceiroId: 'p1', quantidadeHorasParceiro: 120, custoHoraParceiroEspecifico: null });
  });
});
