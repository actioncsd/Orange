import { FiRefreshCw, FiXCircle } from 'react-icons/fi';
import type { Convite, StatusConvite } from '../../../../shared/types/Convite';

const CLASSE_STATUS: Record<StatusConvite, string> = {
  Pendente: 'text-bg-warning',
  Expirado: 'text-bg-danger',
  Aceito: 'text-bg-success',
  Cancelado: 'text-bg-secondary',
};

interface ConvitesListProps {
  convites: Convite[];
  processandoId?: string | null;
  onReenviar: (convite: Convite) => void;
  onCancelar: (convite: Convite) => void;
}

export function ConvitesList({ convites, processandoId = null, onReenviar, onCancelar }: ConvitesListProps) {
  if (convites.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum convite encontrado.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>E-mail</th>
            <th>Projeto</th>
            <th>Perfil</th>
            <th>Enviado em</th>
            <th>Status</th>
            <th className="text-end">Ações</th>
          </tr>
        </thead>
        <tbody>
          {convites.map((convite) => {
            const emAberto = convite.status === 'Pendente' || convite.status === 'Expirado';
            return (
              <tr key={convite.id}>
                <td className="text-break">{convite.email}</td>
                <td>{convite.projetoNome ? `${convite.codigoProjeto} - ${convite.projetoNome}` : '—'}</td>
                <td>{convite.perfil}</td>
                <td>{new Date(convite.dataEnvio).toLocaleDateString('pt-BR')}</td>
                <td><span className={`badge ${CLASSE_STATUS[convite.status]}`}>{convite.status}</span></td>
                <td className="text-end text-nowrap">
                  {emAberto && (
                    <>
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-secondary me-1"
                        onClick={() => onReenviar(convite)}
                        disabled={processandoId === convite.id}
                        aria-label={`Reenviar convite para ${convite.email}`}
                        title="Reenviar convite"
                      >
                        <FiRefreshCw aria-hidden="true" />
                      </button>
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-danger"
                        onClick={() => onCancelar(convite)}
                        disabled={processandoId === convite.id}
                        aria-label={`Cancelar convite para ${convite.email}`}
                        title="Cancelar convite"
                      >
                        <FiXCircle aria-hidden="true" />
                      </button>
                    </>
                  )}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
