import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../../shared/context/AuthContext';
import { Button } from '../../shared/components/Button/Button';
import { PasswordInput } from '../../shared/components/PasswordInput/PasswordInput';
import { isValidEmail } from '../../shared/utils/emailValidation';
import { SessaoNaoGuardadaError } from '../../shared/services/erros';
import styles from './Login.module.css';

/** Endereço da API, para dizer de quem o navegador precisa aceitar cookies. */
function enderecoDaApi(): string {
  const url = import.meta.env.VITE_API_URL;
  if (!url) return 'este site';

  try {
    return new URL(url, window.location.origin).host;
  } catch {
    return 'este site';
  }
}

export function Login() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [email, setEmail] = useState('');
  const [senha, setSenha] = useState('');
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setErro(null);

    if (!isValidEmail(email)) {
      setErro('Informe um email válido.');
      return;
    }

    setCarregando(true);
    try {
      await login(email, senha);
      const destino = (location.state as { from?: string } | null)?.from ?? '/';
      navigate(destino, { replace: true });
    } catch (falha) {
      setErro(falha instanceof SessaoNaoGuardadaError
        ? `Sua senha está correta, mas o navegador não guardou a sessão porque bloqueia cookies de outro site. Libere os cookies de ${enderecoDaApi()} ou entre por outro navegador.`
        : 'Email ou senha inválidos.');
    } finally {
      setCarregando(false);
    }
  }

  return (
    <div className={`${styles.container} d-flex align-items-center justify-content-center p-3`}>
      <div className="card shadow-lg border-0 p-4 p-sm-5" style={{ maxWidth: 400, width: '100%' }}>
        <div className="text-center mb-4">
          <span className={`${styles.logoMark} d-inline-flex align-items-center justify-content-center rounded-3 bg-primary text-white fw-bold mb-3`}>
            AO
          </span>
          <h1 className="h5 mb-1">Action Orange</h1>
          <p className="text-muted small">Controle de horas e projetos</p>
        </div>

        <form onSubmit={handleSubmit} className="d-flex flex-column gap-3">
          <div>
            <label className="form-label" htmlFor="login-email">Email</label>
            <input
              id="login-email"
              aria-label="Email"
              className="form-control"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              autoComplete="username"
              required
            />
          </div>

          <div>
            <label className="form-label" htmlFor="login-senha">Senha</label>
            <PasswordInput
              id="login-senha"
              aria-label="Senha"
              value={senha}
              onChange={(e) => setSenha(e.target.value)}
              autoComplete="current-password"
              required
            />
          </div>

          {erro && <p className="alert alert-danger py-2 mb-0 small">{erro}</p>}

          <Button type="submit" disabled={carregando} className="w-100">
            {carregando ? 'Entrando...' : 'Entrar'}
          </Button>
        </form>

        <p className="text-center text-muted small mt-4 mb-2">
          Ainda não tem conta? <Link to="/registrar">Criar conta</Link>
        </p>
        <p className="text-center small mb-0">
          <Link to="/">← Voltar ao início</Link>
        </p>
      </div>
    </div>
  );
}
