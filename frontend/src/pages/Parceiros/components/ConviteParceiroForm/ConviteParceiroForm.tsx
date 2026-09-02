import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import type { Projeto } from '../../../../shared/types/Projeto';

interface ConviteParceiroFormProps {
  projetos: Projeto[];
  enviando?: boolean;
  onSubmit: (projetoId: string, email: string) => Promise<void>;
  onCancelar: () => void;
}

export function ConviteParceiroForm({
  projetos,
  enviando = false,
  onSubmit,
  onCancelar,
}: ConviteParceiroFormProps) {
  const [projetoId, setProjetoId] = useState('');
  const [email, setEmail] = useState('');

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!projetoId || !email.trim()) return;

    await onSubmit(projetoId, email.trim());
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="row row-cols-1 g-3">
        <div>
          <label className="form-label" htmlFor="projeto-destino">
            Projeto Destino
          </label>

          <select
            id="projeto-destino"
            className="form-select"
            value={projetoId}
            onChange={(event) => setProjetoId(event.target.value)}
            required
            disabled={enviando}
          >
            <option value="">Selecione um projeto</option>

            {projetos.map((projeto) => (
              <option key={projeto.id} value={projeto.id}>
                {projeto.nome} ({projeto.codigoProjeto})
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="email-parceiro">
            E-mail do Parceiro
          </label>

          <input
            id="email-parceiro"
            className="form-control"
            type="email"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            placeholder="parceiro@empresa.com.br"
            required
            disabled={enviando}
          />
        </div>
      </div>

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={enviando}>
          {enviando ? 'Enviando...' : 'Enviar Convite por E-mail'}
        </Button>

        <Button
          type="button"
          variant="ghost"
          onClick={onCancelar}
          disabled={enviando}
        >
          Cancelar
        </Button>
      </div>
    </form>
  );
}