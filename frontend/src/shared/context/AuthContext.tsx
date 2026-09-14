import { createContext, useCallback, useContext, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { authService } from '../services/authService';
import { authStorage } from '../services/authStorage';
import type { LoginResult, UsuarioAutenticado } from '../types/Auth';

interface AuthContextValue {
  usuario: UsuarioAutenticado | null;
  isAuthenticated: boolean;
  login: (email: string, senha: string) => Promise<void>;
  autenticarComResultado: (resultado: LoginResult) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [usuario, setUsuario] = useState<UsuarioAutenticado | null>(
    () => authStorage.getUsuario(),
  );

  const login = useCallback(async (email: string, senha: string) => {
    const resultado = await authService.login(email, senha);

    authStorage.salvar(resultado.token, resultado.usuario);
    setUsuario(resultado.usuario);
  }, []);

  const autenticarComResultado = useCallback((resultado: LoginResult) => {
    authStorage.salvar(resultado.token, resultado.usuario);
    setUsuario(resultado.usuario);
  }, []);

  const logout = useCallback(() => {
    authStorage.limpar();
    setUsuario(null);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      usuario,
      isAuthenticated: usuario !== null,
      login,
      autenticarComResultado,
      logout,
    }),
    [usuario, login, autenticarComResultado, logout],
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