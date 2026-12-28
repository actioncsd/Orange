import { useEffect, useState } from 'react';
import { FiltroPeriodo } from '../../shared/components/FiltroPeriodo/FiltroPeriodo';
import type { ConsultorDoFiltro, FiltroPeriodoValues, ProjetoDoFiltro } from '../../shared/components/FiltroPeriodo/FiltroPeriodo';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { relatoriosService } from '../../shared/services/relatoriosService';
import { projetosService } from '../../shared/services/projetosService';
import { equipeService } from '../../shared/services/equipeService';
import { minhaAreaService } from '../../shared/services/minhaAreaService';
import type { RelatorioParceiro, RelatorioProjeto } from '../../shared/types/Relatorio';
import { useAuth } from '../../shared/context/AuthContext';
import { useToast } from '../../shared/context/ToastContext';
import { hoje } from '../../shared/utils/date';
import { formatarData, formatarHoras, formatarMoeda } from '../../shared/utils/formatters';

function dataMenos(dias: number): string {
  const data = new Date();
  data.setDate(data.getDate() - dias);
  return data.toISOString().slice(0, 10);
}

export function Relatorios() {
  const { usuario } = useAuth();
  const { mostrarErro } = useToast();
  const ehAdmin = usuario?.perfil === 'Administrador';
  const organizacaoId = usuario?.organizacaoId;

  const [projetos, setProjetos] = useState<ProjetoDoFiltro[]>([]);
  const [parceiros, setParceiros] = useState<ConsultorDoFiltro[]>([]);
  const [filtro, setFiltro] = useState<FiltroPeriodoValues>({
    dataInicio: dataMenos(29),
    dataFim: hoje(),
    projetoId: '',
    parceiroId: '',
  });

  const [relatorioProjeto, setRelatorioProjeto] = useState<RelatorioProjeto | null>(null);
  const [relatorioParceiro, setRelatorioParceiro] = useState<RelatorioParceiro | null>(null);
  const [carregando, setCarregando] = useState(false);

  useEffect(() => {
    if (ehAdmin) {
      projetosService.search({}).then(setProjetos).catch(() => setProjetos([]));
      equipeService.listar().then(setParceiros).catch(() => setParceiros([]));
    } else if (organizacaoId) {
      minhaAreaService.listarProjetosDaOrganizacao(organizacaoId).then(setProjetos).catch(() => setProjetos([]));
    }
  }, [ehAdmin, organizacaoId]);

  useEffect(() => {
    let ativo = true;

    if (ehAdmin) {
      if (!filtro.projetoId) {
        setRelatorioProjeto(null);
        return;
      }

      setCarregando(true);
      relatoriosService
        .obterRelatorioProjeto({
          projetoId: filtro.projetoId,
          dataInicio: filtro.dataInicio || undefined,
          dataFim: filtro.dataFim || undefined,
          consultorId: filtro.parceiroId || undefined,
        })
        .then((resultado) => { if (ativo) setRelatorioProjeto(resultado); })
        .catch(() => { if (ativo) mostrarErro('Não foi possível carregar o relatório do projeto.'); })
        .finally(() => { if (ativo) setCarregando(false); });
    } else {
      setCarregando(true);
      relatoriosService
        .obterRelatorioParceiro({
          dataInicio: filtro.dataInicio || undefined,
          dataFim: filtro.dataFim || undefined,
          projetoId: filtro.projetoId || undefined,
        })
        .then((resultado) => { if (ativo) setRelatorioParceiro(resultado); })
        .catch(() => { if (ativo) mostrarErro('Não foi possível carregar o relatório.'); })
        .finally(() => { if (ativo) setCarregando(false); });
    }

    return () => { ativo = false; };
  }, [ehAdmin, filtro, mostrarErro]);

  const relatorio = ehAdmin ? relatorioProjeto : relatorioParceiro;

  return (
    <div className="d-flex flex-column gap-4">
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <FiltroPeriodo valores={filtro} onChange={setFiltro} projetos={projetos} parceiros={parceiros} mostrarFiltroConsultor={ehAdmin} />
      </div>

      {carregando && <Spinner bloco rotulo="Carregando relatório..." />}

      {!carregando && ehAdmin && !filtro.projetoId && (
        <p className="text-muted text-center py-4 mb-0">Selecione um projeto para gerar o relatório.</p>
      )}

      {!carregando && relatorio && (
        <>
          <div className="row row-cols-1 row-cols-sm-2 g-3">
            <div className="card p-3 border-0 shadow-sm">
              <span className="text-muted small">Horas no período</span>
              <span className="h4 mb-0">{formatarHoras(relatorio.horasTotais)}</span>
            </div>
            <div className="card p-3 border-0 shadow-sm">
              <span className="text-muted small">Custo no período</span>
              <span className="h4 mb-0">{formatarMoeda(relatorio.custoTotal)}</span>
            </div>
          </div>

          {ehAdmin && relatorioProjeto && (
            <div className="card p-3 p-md-4 border-0 shadow-sm">
              <h2 className="h5 mb-1">{relatorioProjeto.codigoProjeto} — {relatorioProjeto.nomeProjeto}</h2>
              {relatorioProjeto.controlaCustoEVenda && (
                <>
                  <h3 className="h6 text-muted mt-3 mb-2">Valores planejados</h3>
                  <dl className="row mb-0">
                    <dt className="col-sm-6 col-md-3">Valor de venda</dt>
                    <dd className="col-sm-6 col-md-3">{formatarMoeda(relatorioProjeto.valorVenda)}</dd>
                    <dt className="col-sm-6 col-md-3">Custo comercial planejado</dt>
                    <dd className="col-sm-6 col-md-3">{formatarMoeda(relatorioProjeto.custoComercialPlanejado)}</dd>
                    <dt className="col-sm-6 col-md-3">Impostos</dt>
                    <dd className="col-sm-6 col-md-3">{formatarMoeda(relatorioProjeto.impostos)}</dd>
                    <dt className="col-sm-6 col-md-3">Margem planejada</dt>
                    <dd className="col-sm-6 col-md-3">{formatarMoeda(relatorioProjeto.margemPlanejada)}</dd>
                  </dl>
                </>
              )}
              <h3 className="h6 text-muted mt-3 mb-2">Total por consultor</h3>
              {relatorioProjeto.totaisPorConsultor.length === 0 ? (
                <p className="text-muted mb-0">Sem apontamentos no período.</p>
              ) : (
                <div className="table-responsive mb-3">
                  <table className="table table-sm align-middle mb-0">
                    <thead>
                      <tr>
                        <th>Consultor</th>
                        <th className="text-end">Horas</th>
                        <th className="text-end">Custo</th>
                      </tr>
                    </thead>
                    <tbody>
                      {relatorioProjeto.totaisPorConsultor.map((item) => (
                        <tr key={item.nomeParceiro}>
                          <td>{item.nomeParceiro}</td>
                          <td className="text-end">{formatarHoras(item.horas)}</td>
                          <td className="text-end">{formatarMoeda(item.custo)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          )}

          <div className="card p-3 p-md-4 border-0 shadow-sm">
            <h3 className="h6 mb-3">Detalhamento</h3>
            {relatorio.detalhamento.length === 0 ? (
              <p className="text-muted text-center py-4 mb-0">Nenhum apontamento no período selecionado.</p>
            ) : (
              <div className="table-responsive">
                <table className="table table-hover align-middle mb-0">
                  <thead>
                    <tr>
                      {ehAdmin && <th>Consultor</th>}
                      <th>Data</th>
                      <th>Atividade</th>
                      <th className="text-end">Horas</th>
                      <th className="text-end">Custo</th>
                    </tr>
                  </thead>
                  <tbody>
                    {relatorio.detalhamento.map((item, indice) => (
                      <tr key={`${item.dataApontamento}-${item.nomeParceiro}-${indice}`}>
                        {ehAdmin && <td>{item.nomeParceiro}</td>}
                        <td>{formatarData(item.dataApontamento)}</td>
                        <td>{item.descricaoAtividade}</td>
                        <td className="text-end">{formatarHoras(item.horasAlocadas)}</td>
                        <td className="text-end">{formatarMoeda(item.custoApontamento)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      )}
    </div>
  );
}
