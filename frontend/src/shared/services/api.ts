import axios from 'axios';
import type { AxiosResponseHeaders, RawAxiosResponseHeaders } from 'axios';

const CABECALHO_CSRF = 'x-xsrf-token';
const METODOS_QUE_ALTERAM_DADOS = ['post', 'put', 'patch', 'delete'];

// A sessão vive num cookie HttpOnly enviado pelo navegador; aqui só fica o token antiforgery, em memória.
let tokenCsrf: string | null = null;
let aoPerderSessao: (() => void) | null = null;

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? 'http://localhost:5000',
  withCredentials: true,
});

export function definirTokenCsrf(token: string | null) {
  tokenCsrf = token;
}

/** Registra quem deve ser avisado quando a API responder 401 (sessão expirada ou revogada). */
export function registrarAoPerderSessao(callback: (() => void) | null) {
  aoPerderSessao = callback;
}

function capturarTokenCsrf(headers: AxiosResponseHeaders | RawAxiosResponseHeaders | undefined) {
  // A API reemite o token sempre que a identidade da sessão muda (login, troca de organização, logout).
  const token = headers?.[CABECALHO_CSRF];
  if (typeof token === 'string' && token) {
    tokenCsrf = token;
  }
}

api.interceptors.request.use((config) => {
  if (tokenCsrf && METODOS_QUE_ALTERAM_DADOS.includes((config.method ?? 'get').toLowerCase())) {
    config.headers.set(CABECALHO_CSRF, tokenCsrf);
  }
  return config;
});

api.interceptors.response.use(
  (response) => {
    capturarTokenCsrf(response.headers);
    return response;
  },
  (error) => {
    capturarTokenCsrf(error.response?.headers);
    if (error.response?.status === 401) {
      aoPerderSessao?.();
    }
    return Promise.reject(error);
  },
);
