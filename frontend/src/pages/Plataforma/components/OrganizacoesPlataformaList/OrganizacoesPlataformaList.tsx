import { Fragment } from 'react';
import { FiChevronDown, FiChevronUp, FiPauseCircle, FiPlayCircle } from 'react-icons/fi';
import type { OrganizacaoPlataforma, OrganizacaoPlataformaDetalhe } from '../../../../shared/types/Plataforma';
import { Spinner } from '../../../../shared/components/Spinner/Spinner';

interface OrganizacoesPlataformaListProps {
  organizacoes: OrganizacaoPlataforma[];
  expandidaId: string | null;
  detalhe: OrganizacaoPlataformaDetalhe | null;
  processandoId: string | null;
  onAlternarDetalhe: (organizacao: OrganizacaoPlataforma) => void;
  onAlternarStatus: (organizacao: OrganizacaoPlataforma) => void;
}

function formatarData(dataIso: string | null): string {
  if (!dataIso) return 'Sem apontamentos';
  const [ano, mes, dia] = dataIso.split('-');
  return `${dia}/${mes}/${ano}`;
}

export function OrganizacoesPlataformaList({
  organizacoes, expandidaId, detalhe, processandoId, onAlternarDetalhe, onAlternarStatus,
}: OrganizacoesPlataformaListProps) {
  if (organizacoes.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhuma organização encontrada.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Organização</th>
            <th>Contato</th>
            <th className="text-end">Membros</th>
            <th className="text-end">Projetos ativos</th>
            <th>Último apontamento</th>
            <th>Status</th>
            <th className="text-end">Ações</th>
          </tr>
        </thead>
        <tbody>
          {organizacoes.map((organizacao) => {
            const expandida = expandidaId === organizacao.id;
            return (
              <Fragment key={organizacao.id}>
                <tr>
                  <td>
                    <div className="fw-semibold">{organizacao.nome}</div>
                    <div className="small text-muted">{organizacao.razaoSocial} · {organizacao.cnpj}</div>
                  </td>
                  <td className="small">
                    <div className="text-break">{organizacao.email}</div>
                    <div className="text-muted">{organizacao.telefone} · {organizacao.cidade}/{organizacao.uf}</div>
                  </td>
                  <td className="text-end">
                    {organizacao.membrosAtivos}
                    <div className="small text-muted">{organizacao.administradoresAtivos} admin.</div>
                  </td>
                  <td className="text-end">{organizacao.projetosAtivos}</td>
                  <td>{formatarData(organizacao.ultimoApontamento)}</td>
                  <td>
                    <span className={`badge ${organizacao.ativo ? 'text-bg-success' : 'text-bg-danger'}`}>
                      {organizacao.ativo ? 'Ativa' : 'Suspensa'}
                    </span>
                  </td>
                  <td className="text-end text-nowrap">
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-secondary me-1"
                      onClick={() => onAlternarDetalhe(organizacao)}
                      aria-expanded={expandida}
                      aria-label={`Administradores de ${organizacao.nome}`}
                      title="Administradores"
                    >
                      {expandida ? <FiChevronUp aria-hidden="true" /> : <FiChevronDown aria-hidden="true" />}
                    </button>
                    <button
                      type="button"
                      className={`btn btn-sm ${organizacao.ativo ? 'btn-outline-danger' : 'btn-outline-success'}`}
                      onClick={() => onAlternarStatus(organizacao)}
                      disabled={processandoId === organizacao.id}
                      aria-label={organizacao.ativo ? `Suspender ${organizacao.nome}` : `Reativar ${organizacao.nome}`}
                      title={organizacao.ativo ? 'Suspender' : 'Reativar'}
                    >
                      {organizacao.ativo ? <FiPauseCircle aria-hidden="true" /> : <FiPlayCircle aria-hidden="true" />}
                    </button>
                  </td>
                </tr>
                {expandida && (
                  <tr>
                    <td colSpan={7} className="bg-body-tertiary">
                      {detalhe?.organizacao.id !== organizacao.id ? (
                        <Spinner rotulo="Carregando administradores..." />
                      ) : detalhe.administradores.length === 0 ? (
                        <p className="small text-muted mb-0">Nenhum administrador com acesso.</p>
                      ) : (
                        <ul className="list-unstyled small mb-0" aria-label={`Administradores de ${organizacao.nome}`}>
                          {detalhe.administradores.map((administrador) => (
                            <li key={administrador.email}>
                              <span className="fw-semibold">{administrador.nome}</span> · {administrador.email}
                              {!administrador.ativo && <span className="badge text-bg-secondary ms-2">Inativo</span>}
                            </li>
                          ))}
                        </ul>
                      )}
                    </td>
                  </tr>
                )}
              </Fragment>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
