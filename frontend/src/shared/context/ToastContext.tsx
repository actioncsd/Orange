import { createContext, useCallback, useContext, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { FiCheckCircle, FiAlertCircle } from 'react-icons/fi';

type TipoToast = 'sucesso' | 'erro';

interface Toast {
  id: number;
  tipo: TipoToast;
  mensagem: string;
}

interface ToastContextValue {
  mostrarSucesso: (mensagem: string) => void;
  mostrarErro: (mensagem: string) => void;
}

const ToastContext = createContext<ToastContextValue | undefined>(undefined);

const DURACAO_MS = 4000;

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);

  const remover = useCallback((id: number) => {
    setToasts((atuais) => atuais.filter((t) => t.id !== id));
  }, []);

  const adicionar = useCallback((tipo: TipoToast, mensagem: string) => {
    const id = Date.now() + Math.random();
    setToasts((atuais) => [...atuais, { id, tipo, mensagem }]);
    setTimeout(() => remover(id), DURACAO_MS);
  }, [remover]);

  const value = useMemo<ToastContextValue>(() => ({
    mostrarSucesso: (mensagem) => adicionar('sucesso', mensagem),
    mostrarErro: (mensagem) => adicionar('erro', mensagem),
  }), [adicionar]);

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div className="toast-container position-fixed bottom-0 end-0 p-3" style={{ zIndex: 1090 }}>
        {toasts.map((toast) => (
          <div
            key={toast.id}
            className={`toast show align-items-center border-0 mb-2 text-bg-${toast.tipo === 'sucesso' ? 'success' : 'danger'}`}
            role="alert"
            aria-live="assertive"
          >
            <div className="d-flex">
              <div className="toast-body d-flex align-items-center gap-2">
                {toast.tipo === 'sucesso'
                  ? <FiCheckCircle aria-hidden="true" />
                  : <FiAlertCircle aria-hidden="true" />}
                {toast.mensagem}
              </div>
              <button
                type="button"
                className="btn-close btn-close-white me-2 m-auto"
                aria-label="Fechar notificação"
                onClick={() => remover(toast.id)}
              />
            </div>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast(): ToastContextValue {
  const context = useContext(ToastContext);
  if (!context) throw new Error('useToast deve ser usado dentro de um ToastProvider.');
  return context;
}
