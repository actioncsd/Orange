import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import { Landing } from './Landing';

function renderizar() {
  return render(
    <MemoryRouter>
      <Landing />
    </MemoryRouter>,
  );
}

describe('Landing', () => {
  it('should send every "Criar conta" call to action to the signup page', () => {
    renderizar();

    const chamadas = screen.getAllByRole('link', { name: 'Criar conta' });

    expect(chamadas.length).toBeGreaterThan(0);
    chamadas.forEach((chamada) => expect(chamada).toHaveAttribute('href', '/registrar'));
  });

  it('should send every "Entrar" link to the login page', () => {
    renderizar();

    const links = screen.getAllByRole('link', { name: 'Entrar' });

    expect(links.length).toBeGreaterThan(0);
    links.forEach((link) => expect(link).toHaveAttribute('href', '/login'));
  });
});