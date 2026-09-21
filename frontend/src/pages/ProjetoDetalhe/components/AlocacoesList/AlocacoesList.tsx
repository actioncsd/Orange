import { FiEdit2 } from 'react-icons/fi';
import type { AlocacaoEquipe } from '../../../../shared/types/Equipe';
import { ROTULO_FUNCAO_PARCEIRO } from '../../../../shared/types/Parceiro';
import { formatarHoras, formatarMoeda } from '../../../../shared/utils/formatters';

interface AlocacoesListProps {
  alocacoes: AlocacaoEquipe[];
  onEditar: (alocacao: AlocacaoEquipe) => void;
  onAlternarStatus: (alocacao: AlocacaoEquipe) => void;
}

export function AlocacoesList({ alocacoes, onEditar, onAlternarStatus }: AlocacoesListProps) {
  if (alocacoes.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Ninguém alocado neste projeto ainda.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Pessoa</th>
            <th>Função</th>
            <th>Horas (apontadas / planejadas)</th>
            <th className="text-end">Custo hora</th>
            <th className="text-end">Custo planejado</th>
            <th>Status</th>
            <th className="text-end">Editar</th>
          </tr>
        </thead>
        <tbody>
          {alocacoes.map((alocacao) => {
            const percentual = Math.min(100, Math.round((alocacao.horasApontadas / alocacao.quantidadeHorasParceiro) * 100));
            return (
              <tr key={alocacao.id}>
                <td>
                  <div className="fw-semibold">{alocacao.nome}</div>
                  {!alocacao.possuiAcesso && <span className="badge text-bg-warning">Sem acesso</span>}
                  {alocacao.possuiAcesso && !alocacao.membroAtivo && <span className="badge text-bg-secondary">Inativo na organização</span>}
                  {alocacao.possuiAcesso && alocacao.membroAtivo && <div className="small text-muted text-break">{alocacao.email}</div>}
                </td>
                <td>{ROTULO_FUNCAO_PARCEIRO[alocacao.funcao]}</td>
                <td style={{ minWidth: 180 }}>
                  <div className="small">{formatarHoras(alocacao.horasApontadas)} / {formatarHoras(alocacao.quantidadeHorasParceiro)}</div>
                  <div
                    className="progress"
                    role="progressbar"
                    aria-label={`Horas apontadas por ${alocacao.nome}`}
                    aria-valuenow={percentual}
                    aria-valuemin={0}
                    aria-valuemax={100}
                    style={{ height: 6 }}
                  >
                    <div className={`progress-bar ${alocacao.horasApontadas > alocacao.quantidadeHorasParceiro ? 'bg-danger' : ''}`} style={{ width: `${percentual}%` }} />
                  </div>
                </td>
                <td className="text-end">
                  {formatarMoeda(alocacao.custoHoraEfetivo)}
                  {alocacao.custoHoraParceiro === null && <div className="small text-muted">do membro</div>}
                </td>
                <td className="text-end">{formatarMoeda(alocacao.custoParceiroProjeto)}</td>
                <td>
                  <div className="form-check form-switch mb-0">
                    <input
                      className="form-check-input"
                      type="checkbox"
                      role="switch"
                      checked={alocacao.ativo}
                      onChange={() => onAlternarStatus(alocacao)}
                      aria-label={alocacao.ativo ? `Inativar alocação de ${alocacao.nome}` : `Ativar alocação de ${alocacao.nome}`}
                    />
                    <label className="form-check-label small">{alocacao.ativo ? 'Ativa' : 'Inativa'}</label>
                  </div>
                </td>
                <td className="text-end">
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => onEditar(alocacao)} aria-label={`Editar alocação de ${alocacao.nome}`}>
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
