import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ConviteForm } from './ConviteForm';
import type { Projeto } from '../../types/Projeto';

const projetos: Projeto[] = [
  {
    id: 'proj1', organizacaoId: 'o1', contaId: 'c1', codigoProjeto: 'P001', nome: 'Projeto X', descricao: '', gerenteResponsavelId: 'g1',
    tipoDeProjetoId: 't1', tipoProjeto: 'Projeto Fechado', tipoProjetoSigla: 'PF', controlaCustoEVenda: true, codigoProposta: null,
    temArquivoProposta: false, custoComercialPlanejado: 1000, valorVenda: 2000, impostos: 100, margemPlanejada: 900, ativo: true,
  },
];

describe('ConviteForm', () => {
  it('should send the conditions chosen by the inviter with the project allocation', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined);
    render(<ConviteForm projetos={projetos} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('E-mail'), 'pessoa@empresa.com.br');
    await userEvent.selectOptions(screen.getByLabelText('Perfil de acesso'), 'Gestor');
    await userEvent.selectOptions(screen.getByLabelText('Função'), 'Qa');
    await userEvent.type(screen.getByLabelText('Custo hora (R$)'), '75');
    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'proj1');
    await userEvent.type(screen.getByLabelText('Horas planejadas no projeto'), '120');
    await userEvent.click(screen.getByRole('button', { name: 'Enviar convite' }));

    expect(onSubmit).toHaveBeenCalledWith({
      email: 'pessoa@empresa.com.br',
      perfil: 'Gestor',
      funcao: 'Qa',
      tipoContrato: 'CltPj8Horas',
      custoHora: 75,
      projetoId: 'proj1',
      horasPlanejadas: 120,
      custoHoraEspecifico: null,
    });
  });

  it('should allow inviting only to the organization, without allocation fields', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined);
    render(<ConviteForm projetos={projetos} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('E-mail'), 'pessoa@empresa.com.br');
    await userEvent.type(screen.getByLabelText('Custo hora (R$)'), '0');
    expect(screen.queryByLabelText('Horas planejadas no projeto')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Enviar convite' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({ projetoId: null, horasPlanejadas: null, custoHora: 0 }));
  });

  it('should invite a legacy partner keeping their record and conditions', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined);
    render(
      <ConviteForm
        parceiroLegado={{ id: 'legado1', nome: 'Carlos Legado', funcao: 'Qa', tipoContrato: 'Estagiario6Horas', custoHora: 40 }}
        onSubmit={onSubmit}
        onCancelar={vi.fn()}
      />,
    );

    expect(screen.getByRole('note')).toHaveTextContent('Carlos Legado');
    await userEvent.type(screen.getByLabelText('E-mail'), 'carlos@empresa.com.br');
    await userEvent.click(screen.getByRole('button', { name: 'Enviar convite' }));

    expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      email: 'carlos@empresa.com.br', funcao: 'Qa', tipoContrato: 'Estagiario6Horas', custoHora: 40, parceiroExistenteId: 'legado1',
    }));
  });

  it('should require planned hours when a project is selected', async () => {
    const onSubmit = vi.fn();
    render(<ConviteForm projetos={projetos} onSubmit={onSubmit} onCancelar={vi.fn()} />);

    await userEvent.type(screen.getByLabelText('E-mail'), 'pessoa@empresa.com.br');
    await userEvent.type(screen.getByLabelText('Custo hora (R$)'), '50');
    await userEvent.selectOptions(screen.getByLabelText('Projeto'), 'proj1');
    await userEvent.click(screen.getByRole('button', { name: 'Enviar convite' }));

    expect(screen.getByRole('alert')).toHaveTextContent('horas planejadas');
    expect(onSubmit).not.toHaveBeenCalled();
  });
});
