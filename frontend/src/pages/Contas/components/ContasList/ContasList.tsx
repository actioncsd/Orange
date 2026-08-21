import { FiEdit2 } from 'react-icons/fi';
import type { Conta } from '../../../../shared/types/Conta';

interface ContasListProps {
  contas: Conta[];
  organizacoes?: Record<string, string>;
  onEditar: (conta: Conta) => void;
  onAtivar: (conta: Conta) => void;
  onInativar: (conta: Conta) => void;
}

export function ContasList({ contas, organizacoes, onEditar, onAtivar, onInativar }: ContasListProps) {
  if (contas.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhuma conta encontrada.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            {organizacoes && <th>Organização</th>}
            <th>Nome</th>
            <th>CNPJ</th>
            <th>Cidade/UF</th>
            <th>Status</th>
            <th className="text-end">Editar</th>
          </tr>
        </thead>
        <tbody>
          {contas.map((conta) => (
            <tr key={conta.id}>
              {organizacoes && <td>{organizacoes[conta.organizacaoId] ?? '—'}</td>}
              <td>{conta.nome}</td>
              <td>{conta.cnpj}</td>
              <td>{conta.cidade}/{conta.uf}</td>
              <td>
                <div className="form-check form-switch mb-0">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    checked={conta.ativo}
                    onChange={() => (conta.ativo ? onInativar(conta) : onAtivar(conta))}
                    aria-label={conta.ativo ? `Inativar ${conta.nome}` : `Ativar ${conta.nome}`}
                  />
                  <label className="form-check-label small">{conta.ativo ? 'Ativo' : 'Inativo'}</label>
                </div>
              </td>
              <td className="text-end">
                <button className="btn btn-sm btn-outline-secondary" onClick={() => onEditar(conta)} aria-label={`Editar ${conta.nome}`}>
                  <FiEdit2 aria-hidden="true" />
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
