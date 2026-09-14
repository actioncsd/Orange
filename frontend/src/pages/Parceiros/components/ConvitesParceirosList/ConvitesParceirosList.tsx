import { FiRefreshCw } from 'react-icons/fi';

export type StatusConvite =
  | 'Pendente'
  | 'Expirado'
  | 'Cadastro Concluído';

export interface ConviteParceiro {
  id: string;
  email: string;
  projeto: string;
  dataEnvio: string;
  status: StatusConvite;
}

interface ConvitesParceirosListProps {
  convites: ConviteParceiro[];
  reenviandoId?: string | null;
  onReenviar: (convite: ConviteParceiro) => Promise<void>;
}

export function ConvitesParceirosList({
  convites,
  reenviandoId = null,
  onReenviar,
}: ConvitesParceirosListProps) {
  if (convites.length === 0) {
    return (
      <p className="text-muted text-center py-4 mb-0">
        Nenhum convite encontrado.
      </p>
    );
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>E-mail</th>
            <th>Projeto</th>
            <th>Data Envio</th>
            <th>Status</th>
            <th className="text-end">Ações</th>
          </tr>
        </thead>

        <tbody>
          {convites.map((convite) => (
            <tr key={convite.id}>
              <td>{convite.email}</td>

              <td>{convite.projeto}</td>

              <td>{convite.dataEnvio}</td>

              <td>
                <span
                  className={`badge ${
                    convite.status === 'Pendente'
                      ? 'text-bg-warning'
                      : convite.status === 'Expirado'
                        ? 'text-bg-danger'
                        : 'text-bg-success'
                  }`}
                >
                  {convite.status}
                </span>
              </td>

              <td className="text-end">
                {(convite.status === 'Pendente' ||
                  convite.status === 'Expirado') && (
                  <button
                    type="button"
                    className="btn btn-sm btn-outline-secondary"
                    onClick={() => onReenviar(convite)}
                    disabled={reenviandoId === convite.id}
                    aria-label={`Reenviar convite para ${convite.email}`}
                    title="Reenviar convite"
                  >
                    <FiRefreshCw aria-hidden="true" />
                  </button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}