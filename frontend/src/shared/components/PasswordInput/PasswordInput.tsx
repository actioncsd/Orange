import { useId, useState } from 'react';
import type { InputHTMLAttributes } from 'react';
import { FiEye, FiEyeOff } from 'react-icons/fi';

type PasswordInputProps = Omit<InputHTMLAttributes<HTMLInputElement>, 'type' | 'id'> & {
  id?: string;
};

/** Campo de senha com botão para alternar a visibilidade do texto digitado. */
export function PasswordInput({ className, ...rest }: PasswordInputProps) {
  const [visivel, setVisivel] = useState(false);
  const gerarId = useId();
  const id = rest.id ?? gerarId;

  return (
    <div className="input-group">
      <input id={id} type={visivel ? 'text' : 'password'} className={`form-control ${className ?? ''}`} {...rest} />
      <button
        type="button"
        className="btn btn-outline-secondary"
        onClick={() => setVisivel((atual) => !atual)}
        aria-label={visivel ? 'Ocultar senha' : 'Mostrar senha'}
        aria-pressed={visivel}
        tabIndex={-1}
      >
        {visivel ? <FiEyeOff aria-hidden="true" /> : <FiEye aria-hidden="true" />}
      </button>
    </div>
  );
}
