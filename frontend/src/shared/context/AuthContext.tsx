import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { isAxiosError } from 'axios';
import { authService } from '../services/authService';
import { registrarAoPerderSessao } from '../services/api';
import { SessaoNaoGuardadaError } from '../services/erros';
import type { OrganizacaoDaSessao, Sessao, UsuarioAutenticado } from '../types/Auth';

interface AuthContextValue {
  usuario: UsuarioAutenticado | null;
  organizacoes: OrganizacaoDaSessao[];
  ehAdminPlataforma: boolean;
  isAuthenticated: boolean;
  /** Verdadeiro enquanto a sessão do cookie ainda está sendo consultada na inicialização. */
  carregando: boolean;
  login: (email: string, senha: string) => Promise<void>;
  logout: () => Promise<void>;
  trocarOrganizacao: (organizacaoId: string) => Promise<void>;
  /** Relê a sessão do servidor (ex.: depois de um cadastro ou aceite de convite, que já abrem a sessão). */
  recarregarSessao: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [sessao, setSessao] = useState<Sessao | null>(null);
  const [carregando, setCarregando] = useState(true);

  useEffect(() => {
    registrarAoPerderSessao(() => setSessao(null));
    return () => registrarAoPerderSessao(null);
  }, []);

  useEffect(() => {
    let cancelado = false;

    async function carregarSessao() {
      try {
        await authService.obterTokenCsrf();
        const atual = await authService.obterSessao();
        if (!cancelado) setSessao(atual);
      } catch {
        if (!cancelado) setSessao(null);
      } finally {
        if (!cancelado) setCarregando(false);
      }
    }

    carregarSessao();
    return () => {
      cancelado = true;
    };
  }, []);

  const login = useCallback(async (email: string, senha: string) => {
    const sessaoAberta = await authService.login(email, senha);

    try {
      // Confirma que o cookie ficou no navegador: com a API em outro site, ele pode ser descartado silenciosamente.
      await authService.obterSessao();
    } catch (erro) {
      setSessao(null);
      if (isAxiosError(erro) && erro.response?.status === 401) throw new SessaoNaoGuardadaError();
      throw erro;
    }

    setSessao(sessaoAberta);
  }, []);

  const logout = useCallback(async () => {
    try {
      await authService.logout();
    } catch {
      // Sessão já expirada no servidor: basta limpar o estado local.
    } finally {
      setSessao(null);
    }
  }, []);

  const trocarOrganizacao = useCallback(async (organizacaoId: string) => {
    setSessao(await authService.trocarOrganizacao(organizacaoId));
  }, []);

  const recarregarSessao = useCallback(async () => {
    setSessao(await authService.obterSessao());
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      usuario: sessao?.usuario ?? null,
      organizacoes: sessao?.organizacoes ?? [],
      ehAdminPlataforma: sessao?.ehAdminPlataforma ?? false,
      isAuthenticated: sessao !== null,
      carregando,
      login,
      logout,
      trocarOrganizacao,
      recarregarSessao,
    }),
    [sessao, carregando, login, logout, trocarOrganizacao, recarregarSessao],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error('useAuth deve ser usado dentro de um AuthProvider.');
  }

  return context;
}
