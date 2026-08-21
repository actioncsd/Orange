import type { UsuarioAutenticado } from '../types/Auth';

const TOKEN_KEY = 'action-orange:token';
const USUARIO_KEY = 'action-orange:usuario';

export const authStorage = {
  getToken: (): string | null => localStorage.getItem(TOKEN_KEY),

  getUsuario: (): UsuarioAutenticado | null => {
    const raw = localStorage.getItem(USUARIO_KEY);
    return raw ? (JSON.parse(raw) as UsuarioAutenticado) : null;
  },

  salvar: (token: string, usuario: UsuarioAutenticado) => {
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(USUARIO_KEY, JSON.stringify(usuario));
  },

  limpar: () => {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USUARIO_KEY);
  },
};
