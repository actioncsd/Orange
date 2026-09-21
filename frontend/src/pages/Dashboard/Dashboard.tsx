import { useEffect, useState } from 'react';
import { FiClock, FiDollarSign, FiFolder, FiUsers } from 'react-icons/fi';
import {
  Bar, BarChart, CartesianGrid, Cell, Legend, Line, LineChart,
  Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis,
} from 'recharts';
import { CardMetrica } from './components/CardMetrica/CardMetrica';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { FiltroPeriodo } from '../../shared/components/FiltroPeriodo/FiltroPeriodo';
import type { ConsultorDoFiltro, FiltroPeriodoValues, ProjetoDoFiltro } from '../../shared/components/FiltroPeriodo/FiltroPeriodo';
import { dashboardService } from '../../shared/services/dashboardService';
import { projetosService } from '../../shared/services/projetosService';
import { equipeService } from '../../shared/services/equipeService';
import { minhaAreaService } from '../../shared/services/minhaAreaService';
import type { Dashboard as DashboardType } from '../../shared/types/Dashboard';
import { formatarDataCurta, formatarHoras, formatarMoeda } from '../../shared/utils/formatters';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';
import { hoje } from '../../shared/utils/date';

const CORES_GRAFICO = ['#4262ff', '#17a673', '#e5a025', '#e0473e', '#8b5cf6', '#0ea5e9'];

function dataMenos(dias: number): string {
  const data = new Date();
  data.setDate(data.getDate() - dias);
  return data.toISOString().slice(0, 10);
}

export function Dashboard() {
  const { usuario } = useAuth();
  const ehAdmin = usuario?.perfil === 'Administrador';
  const organizacaoId = usuario?.organizacaoId;
  const { mostrarErro } = useToast();
  const [dados, setDados] = useState<DashboardType | null>(null);
  const [carregando, setCarregando] = useState(true);
  const [projetos, setProjetos] = useState<ProjetoDoFiltro[]>([]);
  const [parceiros, setParceiros] = useState<ConsultorDoFiltro[]>([]);
  const [filtro, setFiltro] = useState<FiltroPeriodoValues>({
    dataInicio: dataMenos(29),
    dataFim: hoje(),
    projetoId: '',
    parceiroId: '',
  });

  useEffect(() => {
    if (ehAdmin) {
      projetosService.search({}).then(setProjetos).catch(() => setProjetos([]));
      equipeService.listar().then(setParceiros).catch(() => setParceiros([]));
    } else if (organizacaoId) {
      // Gestor e Colaborador veem os próprios apontamentos: o filtro lista os projetos em que estão alocados.
      minhaAreaService.listarProjetosDaOrganizacao(organizacaoId).then(setProjetos).catch(() => setProjetos([]));
    }
  }, [ehAdmin, organizacaoId]);

  useEffect(() => {
    let ativo = true;
    setCarregando(true);

    dashboardService
      .obter({
        dataInicio: filtro.dataInicio || undefined,
        dataFim: filtro.dataFim || undefined,
        projetoId: filtro.projetoId || undefined,
        parceiroId: filtro.parceiroId || undefined,
      })
      .then((resultado) => {
        if (ativo) setDados(resultado);
      })
      .catch(() => {
        if (ativo) mostrarErro('Não foi possível carregar o dashboard.');
      })
      .finally(() => {
        if (ativo) setCarregando(false);
      });

    return () => {
      ativo = false;
    };
  }, [filtro, mostrarErro]);

  return (
    <div className="d-flex flex-column gap-4">
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <FiltroPeriodo valores={filtro} onChange={setFiltro} projetos={projetos} parceiros={parceiros} mostrarFiltroConsultor={ehAdmin} />
      </div>

      {carregando ? <Spinner bloco rotulo="Carregando indicadores..." /> : <DashboardConteudo dados={dados} />}
    </div>
  );
}

function DashboardConteudo({ dados }: { dados: DashboardType | null }) {

  if (!dados) {
    return <p className="text-muted text-center py-5 mb-0">Nenhum dado disponível.</p>;
  }

  const { resumo, horasPorProjeto, horasPorDia, horasPorParceiro } = dados;

  const dadosPorDia = horasPorDia.map((item) => ({ ...item, dataFormatada: formatarDataCurta(item.data) }));
  const topProjetos = horasPorProjeto.slice(0, 6);

  return (
    <div className="d-flex flex-column gap-4">
      <div className="row row-cols-1 row-cols-sm-2 row-cols-xl-4 g-3">
        <CardMetrica titulo="Horas no período" valor={formatarHoras(resumo.horasNoPeriodo)} Icon={FiClock} cor="primary" />
        <CardMetrica titulo="Custo no período" valor={formatarMoeda(resumo.custoNoPeriodo)} Icon={FiDollarSign} cor="success" />
        <CardMetrica titulo="Projetos ativos" valor={String(resumo.projetosAtivos)} Icon={FiFolder} cor="info" />
        <CardMetrica titulo="Parceiros ativos" valor={String(resumo.parceirosAtivos)} Icon={FiUsers} cor="warning" />
      </div>

      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h6 mb-3">Horas por dia</h2>
        {dadosPorDia.length === 0 ? (
          <p className="text-muted text-center py-4 mb-0">Sem apontamentos no período.</p>
        ) : (
          <ResponsiveContainer width="100%" height={260}>
            <LineChart data={dadosPorDia}>
              <CartesianGrid strokeDasharray="3 3" stroke="var(--bs-border-color)" />
              <XAxis dataKey="dataFormatada" stroke="var(--bs-secondary-color)" fontSize={12} />
              <YAxis stroke="var(--bs-secondary-color)" fontSize={12} />
              <Tooltip formatter={(valor) => formatarHoras(Number(valor))} />
              <Line type="monotone" dataKey="horas" name="Horas" stroke="#4262ff" strokeWidth={2} dot={false} />
            </LineChart>
          </ResponsiveContainer>
        )}
      </div>

      <div className="row g-4">
        <div className="col-12 col-xl-7">
          <div className="card p-3 p-md-4 border-0 shadow-sm h-100">
            <h2 className="h6 mb-3">Horas por projeto</h2>
            {topProjetos.length === 0 ? (
              <p className="text-muted text-center py-4 mb-0">Sem apontamentos no período.</p>
            ) : (
              <ResponsiveContainer width="100%" height={280}>
                <BarChart data={topProjetos} layout="vertical" margin={{ left: 24 }}>
                  <CartesianGrid strokeDasharray="3 3" stroke="var(--bs-border-color)" />
                  <XAxis type="number" stroke="var(--bs-secondary-color)" fontSize={12} />
                  <YAxis type="category" dataKey="codigoProjeto" stroke="var(--bs-secondary-color)" fontSize={12} width={90} />
                  <Tooltip formatter={(valor) => formatarHoras(Number(valor))} />
                  <Bar dataKey="horas" name="Horas" fill="#4262ff" radius={[0, 4, 4, 0]} />
                </BarChart>
              </ResponsiveContainer>
            )}
          </div>
        </div>

        <div className="col-12 col-xl-5">
          <div className="card p-3 p-md-4 border-0 shadow-sm h-100">
            <h2 className="h6 mb-3">Distribuição por parceiro</h2>
            {horasPorParceiro.length === 0 ? (
              <p className="text-muted text-center py-4 mb-0">Sem apontamentos no período.</p>
            ) : (
              <ResponsiveContainer width="100%" height={280}>
                <PieChart>
                  <Pie data={horasPorParceiro} dataKey="horas" nameKey="nomeParceiro" outerRadius={95} label={false}>
                    {horasPorParceiro.map((item, indice) => (
                      <Cell key={item.nomeParceiro} fill={CORES_GRAFICO[indice % CORES_GRAFICO.length]} />
                    ))}
                  </Pie>
                  <Tooltip formatter={(valor) => formatarHoras(Number(valor))} />
                  <Legend verticalAlign="bottom" height={36} />
                </PieChart>
              </ResponsiveContainer>
            )}
          </div>
        </div>
      </div>

      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h6 mb-3">Custo por projeto</h2>
        {horasPorProjeto.length === 0 ? (
          <p className="text-muted text-center py-4 mb-0">Sem apontamentos no período.</p>
        ) : (
          <div className="table-responsive">
            <table className="table table-hover align-middle mb-0">
              <thead>
                <tr>
                  <th>Código</th>
                  <th>Projeto</th>
                  <th className="text-end">Horas</th>
                  <th className="text-end">Custo</th>
                </tr>
              </thead>
              <tbody>
                {horasPorProjeto.map((item) => (
                  <tr key={item.codigoProjeto}>
                    <td>{item.codigoProjeto}</td>
                    <td>{item.nomeProjeto}</td>
                    <td className="text-end">{formatarHoras(item.horas)}</td>
                    <td className="text-end">{formatarMoeda(item.custo)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
