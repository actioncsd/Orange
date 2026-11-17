import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { minhaAreaService } from '../../shared/services/minhaAreaService';
import type { MeuProjeto } from '../../shared/types/MinhaArea';
import { useToast } from '../../shared/context/ToastContext';
import { Spinner } from '../../shared/components/Spinner/Spinner';

function percentual(apontadas: number, planejadas: number): number {
  return planejadas > 0 ? Math.round((apontadas / planejadas) * 100) : 0;
}

/** Projetos em que o usuário está alocado, agrupados por organização. */
export function MeusProjetos() {
  const { mostrarErro } = useToast();
  const [projetos, setProjetos] = useState<MeuProjeto[]>([]);
  const [carregando, setCarregando] = useState(true);

  useEffect(() => {
    minhaAreaService
      .listarProjetos()
      .then(setProjetos)
      .catch(() => mostrarErro('Não foi possível carregar seus projetos.'))
      .finally(() => setCarregando(false));
  }, [mostrarErro]);

  const porOrganizacao = useMemo(() => {
    const grupos = new Map<string, { nome: string; projetos: MeuProjeto[] }>();
    for (const projeto of projetos) {
      const grupo = grupos.get(projeto.organizacaoId) ?? { nome: projeto.organizacaoNome, projetos: [] };
      grupo.projetos.push(projeto);
      grupos.set(projeto.organizacaoId, grupo);
    }
    return [...grupos.entries()];
  }, [projetos]);

  if (carregando) return <Spinner bloco rotulo="Carregando seus projetos..." />;

  if (projetos.length === 0) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-2">Meus Projetos</h2>
        <p className="text-muted mb-0">Você ainda não está alocado em nenhum projeto. Os projetos para os quais você for convidado aparecem aqui.</p>
      </div>
    );
  }

  return (
    <div className="d-flex flex-column gap-4">
      {porOrganizacao.map(([organizacaoId, grupo]) => (
        <section key={organizacaoId} className="card p-3 p-md-4 border-0 shadow-sm" aria-label={grupo.nome}>
          <h2 className="h5 mb-3">{grupo.nome}</h2>
          <div className="table-responsive">
            <table className="table table-hover align-middle mb-0">
              <thead>
                <tr>
                  <th>Projeto</th>
                  <th className="text-end">Planejadas</th>
                  <th className="text-end">Apontadas</th>
                  <th style={{ minWidth: 140 }}>Consumo</th>
                </tr>
              </thead>
              <tbody>
                {grupo.projetos.map((projeto) => {
                  const consumo = percentual(projeto.horasApontadas, projeto.horasPlanejadas);
                  return (
                    <tr key={projeto.projetoId}>
                      <td>
                        <div>{projeto.codigoProjeto} - {projeto.projetoNome}</div>
                        {!projeto.podeApontar && <span className="text-muted small">Sua função nesta organização não aponta horas</span>}
                      </td>
                      <td className="text-end">{projeto.horasPlanejadas}h</td>
                      <td className="text-end">{projeto.horasApontadas}h</td>
                      <td>
                        <div
                          className="progress"
                          role="progressbar"
                          aria-label={`Consumo de horas de ${projeto.projetoNome}`}
                          aria-valuenow={consumo}
                          aria-valuemin={0}
                          aria-valuemax={100}
                        >
                          <div className={`progress-bar ${consumo > 100 ? 'bg-danger' : ''}`} style={{ width: `${Math.min(consumo, 100)}%` }}>
                            {consumo}%
                          </div>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </section>
      ))}

      <p className="text-muted small mb-0">
        Para registrar horas em qualquer um desses projetos, use <Link to="/apontamentos">Apontamentos</Link>.
      </p>
    </div>
  );
}
