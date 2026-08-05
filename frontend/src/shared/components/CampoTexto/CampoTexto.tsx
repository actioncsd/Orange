import { useId } from 'react';
import type { InputHTMLAttributes, ReactNode } from 'react';

interface CampoTextoProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'id'> {
  label: string;
  erro?: string;
  /** Conteúdo alternativo ao <input> padrão (select, PasswordInput, etc.). */
  children?: ReactNode;
}

export function CampoTexto({ label, erro, children, className, ...rest }: CampoTextoProps) {
  const id = useId();
  const idErro = `${id}-erro`;

  return (
    <div>
      <label className="form-label" htmlFor={id}>{label}</label>
      {children ?? (
        <input
          id={id}
          className={`form-control ${erro ? 'is-invalid' : ''} ${className ?? ''}`}
          aria-invalid={erro ? true : undefined}
          aria-describedby={erro ? idErro : undefined}
          {...rest}
        />
      )}
      {erro && <div id={idErro} className="invalid-feedback d-block">{erro}</div>}
    </div>
  );
}
