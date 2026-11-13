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

const recarregarSessao = vi.fn();

function erroHttp(status: number, data: unknown) {
  const config = { headers: new AxiosHeaders() };
  const response = { status, data, statusText: '', headers: {}, config } as AxiosResponse;
  return new AxiosError('erro', 'ERR_BAD_REQUEST', config, null, response);
}

function renderizar() {
  recarregarSessao.mockResolvedValue(undefined);
  vi.mocked(useAuth).mockReturnValue({
    usuario: null, organizacoes: [], ehAdminPlataforma: false, isAuthenticated: false, carregando: false,
    login: vi.fn(), logout: vi.fn(), trocarOrganizacao: vi.fn(), recarregarSessao,
  });

  return render(
    <MemoryRouter>
      <Registrar />
    </MemoryRouter>,
  );
}

async function preencherTudo() {
  await userEvent.type(screen.getByLabelText('Seu nome'), 'Fulano');
  await userEvent.type(screen.getByLabelText('E-mail'), 'fulano@teste.com');
  await userEvent.type(screen.getByLabelText('Senha'), 'SenhaForte123');
  await userEvent.type(screen.getByLabelText('Nome da organização'), 'Action');
  await userEvent.type(screen.getByLabelText('CNPJ'), '11444777000161');
}

const enviar = () => userEvent.click(screen.getByRole('button', { name: 'Criar conta' }));

describe('Registrar', () => {
  beforeEach(() => vi.resetAllMocks());

  it('should ask only for the 5 required fields, in two blocks', () => {
    renderizar();

    expect(screen.getByRole('heading', { name: 'Criar conta' })).toBeInTheDocument();
    expect(screen.getByText('Leva menos de 1 minuto.')).toBeInTheDocument();
    const seusDados = screen.getByRole('group', { name: 'Seus dados' });
    expect(within(seusDados).getByLabelText('Seu nome')).toBeInTheDocument();
    expect(within(seusDados).getByLabelText('E-mail')).toBeInTheDocument();
    expect(within(seusDados).getByLabelText('Senha')).toBeInTheDocument();
    const suaOrganizacao = screen.getByRole('group', { name: 'Sua organização' });
    expect(within(suaOrganizacao).getByLabelText('Nome da organização')).toBeInTheDocument();
    expect(within(suaOrganizacao).getByLabelText('CNPJ')).toBeInTheDocument();
    expect(screen.getAllByRole('textbox')).toHaveLength(4); // + a senha, que não é textbox
    expect(screen.getByRole('link', { name: /Voltar ao início/ })).toHaveAttribute('href', '/');
    expect(screen.getByRole('link', { name: 'Entrar' })).toHaveAttribute('href', '/login');
  });

  it('should send only the 5 fields, open the session and go to the home page', async () => {
    vi.mocked(authService.cadastrarOrganizacao).mockResolvedValue(undefined);

    renderizar();
    await preencherTudo();
    await enviar();

    await waitFor(() => expect(recarregarSessao).toHaveBeenCalled());
    expect(authService.cadastrarOrganizacao).toHaveBeenCalledWith({
      nomeAdministrador: 'Fulano',
      emailAdministrador: 'fulano@teste.com',
      senha: 'SenhaForte123',
      nome: 'Action',
      cnpj: '11.444.777/0001-61',
    });
  });

  it('should flag empty required fields and focus the first one', async () => {
    renderizar();
    await enviar();

    expect(screen.getAllByText('Campo obrigatório.')).toHaveLength(5);
    const nome = screen.getByLabelText('Seu nome');
    expect(nome).toHaveFocus();
    expect(nome).toHaveAttribute('aria-invalid', 'true');
    expect(nome).toHaveAccessibleDescription('Campo obrigatório.');
    expect(authService.cadastrarOrganizacao).not.toHaveBeenCalled();
  });

  it('should validate a field when leaving it', async () => {
    renderizar();
    await userEvent.type(screen.getByLabelText('E-mail'), 'invalido');
    await userEvent.tab();

    expect(screen.getByLabelText('E-mail')).toHaveAccessibleDescription('Informe um e-mail válido.');
  });

  it('should show the short password and invalid CNPJ messages', async () => {
    renderizar();
    await userEvent.type(screen.getByLabelText('CNPJ'), '11444777000100');
    await userEvent.type(screen.getByLabelText('Senha'), '123');
    await enviar();

    expect(screen.getByLabelText('CNPJ')).toHaveAccessibleDescription('CNPJ inválido.');
    expect(screen.getByLabelText('Senha')).toHaveAccessibleDescription('A senha deve ter no mínimo 8 caracteres.');
  });

  it('should show the duplicated email under the email field with a login link and keep the values', async () => {
    // Formato atual do back (CampoInvalidoException -> ValidationProblemDetails).
    vi.mocked(authService.cadastrarOrganizacao).mockRejectedValue(
      erroHttp(400, { title: 'Dados inválidos.', errors: { EmailAdministrador: ['Este e-mail já está cadastrado.'] } }),
    );

    renderizar();
    await preencherTudo();
    await enviar();

    const email = screen.getByLabelText('E-mail');
    await waitFor(() => expect(email).toHaveAccessibleDescription('Este e-mail já está cadastrado. Entrar?'));
    await waitFor(() => expect(email).toHaveFocus());
    const mensagem = document.getElementById('reg-email-erro')!;
    expect(within(mensagem).getByRole('link', { name: 'Entrar' })).toHaveAttribute('href', '/login');
    expect(screen.getByLabelText('Senha')).toHaveValue('SenhaForte123');
    expect(screen.getByLabelText('Nome da organização')).toHaveValue('Action');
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
        errors: { EmailAdministrador: ['Email inválido.'], Nome: ['Nome da organização é obrigatório.'] },
      }),
    );

    renderizar();
    await preencherTudo();
    await enviar();

    await waitFor(() => expect(screen.getByLabelText('E-mail')).toHaveAccessibleDescription('Informe um e-mail válido.'));
    expect(screen.getByLabelText('Nome da organização')).toHaveAccessibleDescription('Campo obrigatório.');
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
    expect(screen.getByLabelText('Senha')).toHaveValue('SenhaForte123');

    vi.mocked(authService.cadastrarOrganizacao).mockResolvedValueOnce(undefined);
    await enviar();
    await waitFor(() => expect(recarregarSessao).toHaveBeenCalled());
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
