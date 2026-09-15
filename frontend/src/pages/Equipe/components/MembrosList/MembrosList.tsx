import { FiEdit2, FiSend } from 'react-icons/fi';
import { ROTULO_FUNCAO_PARCEIRO, ROTULO_TIPO_CONTRATO } from '../../../../shared/types/Parceiro';
import type { MembroEquipe } from '../../../../shared/types/Equipe';
import { formatarMoeda } from '../../../../shared/utils/formatters';

interface MembrosListProps {
  membros: MembroEquipe[];
  /** Membro da sessão atual: não pode inativar o próprio acesso. */
  parceiroIdLogado?: string | null;
  onEditar: (membro: MembroEquipe) => void;
  onAlternarStatus: (membro: MembroEquipe) => void;
  onConvidar: (membro: MembroEquipe) => void;
}

export function MembrosList({ membros, parceiroIdLogado = null, onEditar, onAlternarStatus, onConvidar }: MembrosListProps) {
  if (membros.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum membro encontrado.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Nome</th>
            <th>Perfil</th>
            <th>Função</th>
            <th>Contrato</th>
            <th className="text-end">Custo hora</th>
            <th>Status</th>
            <th className="text-end">Ações</th>
          </tr>
        </thead>
        <tbody>
          {membros.map((membro) => {
            const ehVoce = membro.id === parceiroIdLogado;
            return (
              <tr key={membro.id}>
                <td>
                  <div className="fw-semibold">
                    {membro.nome}
                    {ehVoce && <span className="badge text-bg-light border ms-2">Você</span>}
                  </div>
                  {membro.possuiAcesso
                    ? <div className="small text-muted text-break">{membro.email}</div>
                    : <span className="badge text-bg-warning">Sem acesso</span>}
                </td>
                <td>{membro.perfil}</td>
                <td>{ROTULO_FUNCAO_PARCEIRO[membro.funcao]}</td>
                <td>{ROTULO_TIPO_CONTRATO[membro.tipoContrato]}</td>
                <td className="text-end">{formatarMoeda(membro.custoHora)}</td>
                <td>
                  <div className="form-check form-switch mb-0">
                    <input
                      className="form-check-input"
                      type="checkbox"
                      role="switch"
                      checked={membro.ativo}
                      disabled={ehVoce}
                      onChange={() => onAlternarStatus(membro)}
                      aria-label={membro.ativo ? `Inativar ${membro.nome}` : `Ativar ${membro.nome}`}
                    />
                    <label className="form-check-label small">{membro.ativo ? 'Ativo' : 'Inativo'}</label>
                  </div>
                </td>
                <td className="text-end text-nowrap">
                  {!membro.possuiAcesso && (
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-primary me-1"
                      onClick={() => onConvidar(membro)}
                      aria-label={`Convidar ${membro.nome}`}
                      title="Enviar convite para dar acesso"
                    >
                      <FiSend aria-hidden="true" />
                    </button>
                  )}
                  <button
                    type="button"
                    className="btn btn-sm btn-outline-secondary"
                    onClick={() => onEditar(membro)}
                    aria-label={`Editar ${membro.nome}`}
                  >
                    <FiEdit2 aria-hidden="true" />
                  </button>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
