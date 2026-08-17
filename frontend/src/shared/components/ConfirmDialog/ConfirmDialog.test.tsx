import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { ConfirmDialog } from './ConfirmDialog';

const props = {
  aberto: true,
  titulo: 'Inativar conta',
  mensagem: 'Tem certeza?',
  onConfirmar: vi.fn(),
  onCancelar: vi.fn(),
};

describe('ConfirmDialog', () => {
  it('should render nothing when closed', () => {
    const { container } = render(<ConfirmDialog {...props} aberto={false} />);

    expect(container).toBeEmptyDOMElement();
  });

  it('should call onConfirmar when confirming', async () => {
    const onConfirmar = vi.fn();
    render(<ConfirmDialog {...props} onConfirmar={onConfirmar} />);

    await userEvent.click(screen.getByRole('button', { name: 'Confirmar' }));

    expect(onConfirmar).toHaveBeenCalledOnce();
  });

  it('should call onCancelar when cancelling', async () => {
    const onCancelar = vi.fn();
    render(<ConfirmDialog {...props} onCancelar={onCancelar} />);

    await userEvent.click(screen.getByRole('button', { name: 'Cancelar' }));

    expect(onCancelar).toHaveBeenCalledOnce();
  });

  it('should call onCancelar when pressing Escape', async () => {
    const onCancelar = vi.fn();
    render(<ConfirmDialog {...props} onCancelar={onCancelar} />);

    await userEvent.keyboard('{Escape}');

    expect(onCancelar).toHaveBeenCalledOnce();
  });

  it('should disable buttons while loading', () => {
    render(<ConfirmDialog {...props} carregando />);

    expect(screen.getByRole('button', { name: 'Processando...' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Cancelar' })).toBeDisabled();
  });
});
