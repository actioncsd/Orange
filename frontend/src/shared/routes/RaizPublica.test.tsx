import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { RaizPublica } from './RaizPublica';

const { useAuthMock } = vi.hoisted(() => ({ useAuthMock: vi.fn() }));

vi.mock('../context/AuthContext', () => ({ useAuth: useAuthMock }));
// O destino real da página inicial muda no passo seguinte; aqui só importa que a porta de entrada o segue.
vi.mock('./paginaInicial', () => ({ paginaInicial: () => '/inicio' }));

const TITULO_DA_LANDING = /Controle de horas e custo dos seus projetos/;

function renderizar() {
  return render(
    <MemoryRouter initialEntries={['/']}>
      <Routes>
        <Route path="/" element={<RaizPublica />} />
        <Route path="/inicio" element={<p>Tela inicial</p>} />
      </Routes>
    </MemoryRouter>,
  );
}

describe('RaizPublica', () => {
  beforeEach(() => {
    useAuthMock.mockReset();
  });

  it('should show the landing page to a visitor', () => {
    useAuthMock.mockReturnValue({ usuario: null, isAuthenticated: false, carregando: false, ehAdminPlataforma: false });

    renderizar();

    expect(screen.getByRole('heading', { level: 1, name: TITULO_DA_LANDING })).toBeInTheDocument();
  });

  it('should show the landing page right away while the session is still loading', () => {
    useAuthMock.mockReturnValue({ usuario: null, isAuthenticated: false, carregando: true, ehAdminPlataforma: false });

    renderizar();

    expect(screen.getByRole('heading', { level: 1, name: TITULO_DA_LANDING })).toBeInTheDocument();
  });

  it('should send a logged user straight to the start page without showing the landing page', () => {
    useAuthMock.mockReturnValue({ usuario: { nome: 'Camila' }, isAuthenticated: true, carregando: false, ehAdminPlataforma: false });

    renderizar();

    expect(screen.getByText('Tela inicial')).toBeInTheDocument();
    expect(screen.queryByRole('heading', { level: 1, name: TITULO_DA_LANDING })).not.toBeInTheDocument();
  });
});