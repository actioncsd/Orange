import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { ToastProvider, useToast } from './ToastContext';

function Consumidor() {
  const { mostrarSucesso, mostrarErro } = useToast();
  return (
    <>
      <button onClick={() => mostrarSucesso('Salvo com sucesso')}>Sucesso</button>
      <button onClick={() => mostrarErro('Falha ao salvar')}>Erro</button>
    </>
  );
}

describe('ToastContext', () => {
  it('should show a success toast', async () => {
    render(<ToastProvider><Consumidor /></ToastProvider>);

    await userEvent.click(screen.getByRole('button', { name: 'Sucesso' }));

    expect(await screen.findByText('Salvo com sucesso')).toBeInTheDocument();
  });

  it('should show an error toast', async () => {
    render(<ToastProvider><Consumidor /></ToastProvider>);

    await userEvent.click(screen.getByRole('button', { name: 'Erro' }));

    expect(await screen.findByText('Falha ao salvar')).toBeInTheDocument();
  });

  it('should dismiss a toast when closing it', async () => {
    render(<ToastProvider><Consumidor /></ToastProvider>);

    await userEvent.click(screen.getByRole('button', { name: 'Sucesso' }));
    await screen.findByText('Salvo com sucesso');

    await userEvent.click(screen.getByRole('button', { name: 'Fechar notificação' }));

    expect(screen.queryByText('Salvo com sucesso')).not.toBeInTheDocument();
  });
});
