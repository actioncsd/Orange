import { act, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AxiosError, AxiosHeaders } from 'axios';
import type { AxiosResponse } from 'axios';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { Registrar } from './Registrar';
import { useAuth } from '../../shared/context/AuthContext';
import { authService } from '../../shared/services/authService';

vi.mock('../../shared/context/AuthContext');
vi.mock('../../shared/services/authService');

function erroHttp(status: number, data: unknown) {
  const config = { headers: new AxiosHeaders() };
  const response = { status, data, statusText: '', headers: {}, config } as AxiosResponse;
  return new AxiosError('erro', 'ERR_BAD_REQUEST', config, null, response);
}

function renderizar() {
  vi.mocked(useAuth).mockReturnValue({
    usuario: null, organizacoes: [], ehAdminPlataforma: false, isAuthenticated: false, carregando: false,
    login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao: vi.fn().mockResolvedValue(undefined),
  });

  return render(
    <MemoryRouter>
      <Registrar />
    </MemoryRouter>,
  );
}

async function preencherTudo() {
  const campos: [string, string][] = [
    ['CNPJ', '11444777000161'], ['Nome da Organização', 'Action'], ['Razão Social', 'Action Ltda'],
    ['Endereço', 'Rua A, 100'], ['Bairro', 'Centro'], ['Cidade', 'Sao Paulo'], ['CEP', '01001-000'], ['UF', 'SP'],
    ['Email da Organização', 'contato@teste.com'], ['Telefone', '(11) 98888-7777'], ['Percentual de Imposto', '6'],
    ['Nome do Administrador', 'Fulano'], ['Email do Administrador', 'fulano@teste.com'], ['Senha do Administrador', 'SenhaForte123'],
  ];
  for (const [rotulo, valor] of campos) {
    await userEvent.type(screen.getByLabelText(rotulo), valor);
  }
}

const enviar = () => userEvent.click(screen.getByRole('button', { name: 'Criar conta' }));

describe('Registrar', () => {
  beforeEach(() => vi.resetAllMocks());

  it('should flag empty required fields and focus the first one', async () => {
    renderizar();
    await enviar();

    expect(screen.getAllByText('Campo obrigatório.').length).toBe(14);
    const cnpj = screen.getByLabelText('CNPJ');
    expect(cnpj).toHaveFocus();
    expect(cnpj).toHaveAttribute('aria-invalid', 'true');
    expect(cnpj).toHaveAccessibleDescription('Campo obrigatório.');
    expect(authService.cadastrarOrganizacao).not.toHaveBeenCalled();
  });

  it('should validate a field when leaving it', async () => {
    renderizar();
    await userEvent.type(screen.getByLabelText('Email do Administrador'), 'invalido');
    await userEvent.tab();

    expect(screen.getByLabelText('Email do Administrador')).toHaveAccessibleDescription('Informe um e-mail válido.');
  });

  it('should show the short password and invalid CNPJ messages', async () => {
    renderizar();
    await userEvent.type(screen.getByLabelText('CNPJ'), '11444777000100');
    await userEvent.type(screen.getByLabelText('Senha do Administrador'), '123');
    await enviar();

    expect(screen.getByText('CNPJ inválido.')).toBeInTheDocument();
    expect(screen.getByText('A senha deve ter no mínimo 8 caracteres.')).toBeInTheDocument();
  });

  it('should show the duplicated email under the email field with a login link and keep the values', async () => {
    // Formato atual do back (CampoInvalidoException -> ValidationProblemDetails).
    vi.mocked(authService.cadastrarOrganizacao).mockRejectedValue(
      erroHttp(400, { title: 'Dados inválidos.', errors: { EmailAdministrador: ['Este e-mail já está cadastrado.'] } }),
    );

    renderizar();
    await preencherTudo();
    await enviar();

    const email = screen.getByLabelText('Email do Administrador');
    await waitFor(() => expect(email).toHaveAccessibleDescription('Este e-mail já está cadastrado. Entrar?'));
    const mensagem = document.getElementById('reg-email-admin-erro')!;
    expect(within(mensagem).getByRole('link', { name: 'Entrar' })).toHaveAttribute('href', '/login');
    expect(screen.getByLabelText('Senha do Administrador')).toHaveValue('SenhaForte123');
    expect(screen.getByLabelText('Nome da Organização')).toHaveValue('Action');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('should show the duplicated CNPJ under the CNPJ field', async () => {
    vi.mocked(authService.cadastrarOrganizacao).mockRejectedValue(
      erroHttp(400, { title: 'Dados inválidos.', errors: { Cnpj: ['Já existe uma organização com este CNPJ.'] } }),
    );

    renderizar();
    await preencherTudo();
    await enviar();

    await waitFor(() =>
      expect(screen.getByLabelText('CNPJ')).toHaveAccessibleDescription('Já existe uma organização com este CNPJ.'),
    );
  });

  it('should still place duplicates from the legacy { error } format on the right field', async () => {
    vi.mocked(authService.cadastrarOrganizacao).mockRejectedValue(
      erroHttp(400, { error: 'Já existe uma organização cadastrada com este CNPJ.' }),
    );

    renderizar();
    await preencherTudo();
    await enviar();

    await waitFor(() =>
      expect(screen.getByLabelText('CNPJ')).toHaveAccessibleDescription('Já existe uma organização com este CNPJ.'),
    );
  });

  it('should map server validation errors to the screen messages', async () => {
    vi.mocked(authService.cadastrarOrganizacao).mockRejectedValue(
      erroHttp(400, {
        title: 'Dados inválidos.',
        errors: { EmailAdministrador: ['Email inválido.'], NomeAdministrador: ['Nome é obrigatório.'] },
      }),
    );

    renderizar();
    await preencherTudo();
    await enviar();

    await waitFor(() =>
      expect(screen.getByLabelText('Email do Administrador')).toHaveAccessibleDescription('Informe um e-mail válido.'),
    );
    expect(screen.getByLabelText('Nome do Administrador')).toHaveAccessibleDescription('Campo obrigatório.');
    // Sem erro geral: tudo foi associado a um campo.
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('should submit only once on double click and show "Criando…"', async () => {
    let concluir: () => void = () => {};
    vi.mocked(authService.cadastrarOrganizacao).mockReturnValue(new Promise<void>((resolve) => { concluir = resolve; }));

    renderizar();
    await preencherTudo();
    await userEvent.dblClick(screen.getByRole('button', { name: 'Criar conta' }));

    expect(screen.getByRole('button', { name: 'Criando…' })).toBeDisabled();
    expect(authService.cadastrarOrganizacao).toHaveBeenCalledTimes(1);
    // Conclui o cadastro dentro do act para a navegação pós-sucesso não vazar para fora do teste.
    await act(async () => concluir());
  });

  it('should show the generic message when the API is down and allow resubmitting', async () => {
    vi.mocked(authService.cadastrarOrganizacao).mockRejectedValueOnce(new AxiosError('Network Error', 'ERR_NETWORK'));

    renderizar();
    await preencherTudo();
    await enviar();

    expect(await screen.findByRole('alert')).toHaveTextContent('Não foi possível criar sua conta agora. Tente novamente.');
    expect(screen.getByLabelText('Senha do Administrador')).toHaveValue('SenhaForte123');

    vi.mocked(authService.cadastrarOrganizacao).mockResolvedValueOnce(undefined);
    await enviar();
    expect(authService.cadastrarOrganizacao).toHaveBeenCalledTimes(2);
  });

  it('should tell the user to wait when rate limited', async () => {
    vi.mocked(authService.cadastrarOrganizacao).mockRejectedValue(erroHttp(429, ''));

    renderizar();
    await preencherTudo();
    await enviar();

    expect(await screen.findByRole('alert')).toHaveTextContent('Muitas tentativas. Aguarde um minuto.');
  });
});
