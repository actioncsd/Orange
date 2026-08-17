import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { PasswordInput } from './PasswordInput';

describe('PasswordInput', () => {
  it('should render as a password field by default', () => {
    render(<PasswordInput aria-label="Senha" value="segredo123" onChange={vi.fn()} />);

    expect(screen.getByLabelText('Senha')).toHaveAttribute('type', 'password');
  });

  it('should reveal the typed password when the eye button is clicked', async () => {
    render(<PasswordInput aria-label="Senha" value="segredo123" onChange={vi.fn()} />);

    await userEvent.click(screen.getByRole('button', { name: 'Mostrar senha' }));

    expect(screen.getByLabelText('Senha')).toHaveAttribute('type', 'text');
    expect(screen.getByRole('button', { name: 'Ocultar senha' })).toBeInTheDocument();
  });

  it('should hide the password again on a second click', async () => {
    render(<PasswordInput aria-label="Senha" value="segredo123" onChange={vi.fn()} />);

    await userEvent.click(screen.getByRole('button', { name: 'Mostrar senha' }));
    await userEvent.click(screen.getByRole('button', { name: 'Ocultar senha' }));

    expect(screen.getByLabelText('Senha')).toHaveAttribute('type', 'password');
  });
});
