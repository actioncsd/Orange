import { FiEdit2 } from 'react-icons/fi';
import { ROTULO_FUNCAO_PARCEIRO, ROTULO_TIPO_CONTRATO } from '../../../../shared/types/Parceiro';
import type { Parceiro } from '../../../../shared/types/Parceiro';

interface ParceirosListProps {
  parceiros: Parceiro[];
  organizacoes?: Record<string, string>;
  onEditar: (parceiro: Parceiro) => void;
  onAtivar: (parceiro: Parceiro) => void;
  onInativar: (parceiro: Parceiro) => void;
}

export function ParceirosList({ parceiros, organizacoes, onEditar, onAtivar, onInativar }: ParceirosListProps) {
  if (parceiros.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum parceiro encontrado.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            {organizacoes && <th>Organização</th>}
            <th>Nome</th>
            <th>Função</th>
            <th>Tipo de Contrato</th>
            <th>Custo Hora</th>
            <th>Status</th>
            <th className="text-end">Editar</th>
          </tr>
        </thead>
        <tbody>
          {parceiros.map((parceiro) => (
            <tr key={parceiro.id}>
              {organizacoes && <td>{organizacoes[parceiro.organizacaoId] ?? '—'}</td>}
              <td>{parceiro.nome}</td>
              <td>{ROTULO_FUNCAO_PARCEIRO[parceiro.funcao]}</td>
              <td>{ROTULO_TIPO_CONTRATO[parceiro.tipoContrato]}</td>
              <td>{parceiro.custoHora}</td>
              <td>
                <div className="form-check form-switch mb-0">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    checked={parceiro.ativo}
                    onChange={() => (parceiro.ativo ? onInativar(parceiro) : onAtivar(parceiro))}
                    aria-label={parceiro.ativo ? `Inativar ${parceiro.nome}` : `Ativar ${parceiro.nome}`}
                  />
                  <label className="form-check-label small">{parceiro.ativo ? 'Ativo' : 'Inativo'}</label>
                </div>
              </td>
              <td className="text-end">
                <button className="btn btn-sm btn-outline-secondary" onClick={() => onEditar(parceiro)} aria-label={`Editar ${parceiro.nome}`}>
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
