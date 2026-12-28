import { useEffect, useState } from 'react';
import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { FiltrosVinculos } from './components/FiltrosVinculos/FiltrosVinculos';
import type { FiltrosDaMatriz } from './components/FiltrosVinculos/FiltrosVinculos';
import { MatrizVinculos } from './components/MatrizVinculos/MatrizVinculos';
import { Button } from '../../shared/components/Button/Button';
import { Paginacao } from '../../shared/components/Paginacao/Paginacao';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { vinculosService } from '../../shared/services/vinculosService';
import type { OpcoesDeVinculos } from '../../shared/services/vinculosService';
import type { MatrizDeVinculos, VisaoDosVinculos } from '../../shared/types/Vinculo';
import { mensagemDeErro } from '../../shared/utils/erroApi';
import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';

const LINHAS_POR_PAGINA = 50;

/** A API pagina só as linhas: acima deste número de colunas, a tela pede um filtro em vez de montar a matriz. */
const LIMITE_DE_COLUNAS = 50;

const FILTROS_INICIAIS: FiltrosDaMatriz = { busca: '', projetoId: '', parceiroId: '', tipoDeProjetoId: '', situacao: 'todos' };

type Consulta = { estado: 'carregando' } | { estado: 'erro'; mensagem: string } | { estado: 'pronta'; matriz: MatrizDeVinculos };

/** Quem trabalha em quê: Administrador vê todos os projetos ativos; o Gestor, só os que gerencia. */
export function Vinculos() {
  const { usuario } = useAuth();
  const { mostrarErro } = useToast();
  const ehAdministrador = usuario?.perfil === 'Administrador';

  const [filtros, setFiltros] = useState(FILTROS_INICIAIS);
  const [visao, setVisao] = useState<VisaoDosVinculos>('PorColaborador');
  const [pagina, setPagina] = useState(1);
  const [tentativa, setTentativa] = useState(0);
  const [opcoes, setOpcoes] = useState<OpcoesDeVinculos>({ projetos: [], colaboradores: [] });
  const [consulta, setConsulta] = useState<Consulta>({ estado: 'carregando' });

  const { projetoId, parceiroId, tipoDeProjetoId, situacao } = filtros;
  const busca = useDebouncedValue(filtros.busca).trim();

  useEffect(() => {
    vinculosService.listarOpcoes()
      .then(setOpcoes)
      .catch(() => mostrarErro('Não foi possível carregar as opções dos filtros.'));
  }, [mostrarErro]);

  useEffect(() => {
    // Trocar filtros rápido dispara consultas em paralelo: só a última pode chegar à tela.
    let descartada = false;
    setConsulta({ estado: 'carregando' });

    vinculosService.obterMatriz({
      projetoId: projetoId || undefined,
      parceiroId: parceiroId || undefined,
      tipoDeProjetoId: tipoDeProjetoId || undefined,
      ativo: statusParaAtivo(situacao),
      busca: busca || undefined,
      visao,
      pagina,
      tamanho: LINHAS_POR_PAGINA,
    })
      .then((matriz) => { if (!descartada) setConsulta({ estado: 'pronta', matriz }); })
      .catch((erro) => {
        if (!descartada) setConsulta({ estado: 'erro', mensagem: mensagemDeErro(erro, 'Não foi possível carregar os vínculos.') });
      });

    return () => { descartada = true; };
  }, [projetoId, parceiroId, tipoDeProjetoId, situacao, busca, visao, pagina, tentativa]);

  function alterarFiltros(alteracao: Partial<FiltrosDaMatriz>) {
    setFiltros((atuais) => ({ ...atuais, ...alteracao }));
    setPagina(1);
  }

  function alterarVisao(nova: VisaoDosVinculos) {
    setVisao(nova);
    setPagina(1);
  }

  function renderizarMatriz(matriz: MatrizDeVinculos) {
    if (matriz.projetos.length === 0) {
      if (projetoId || tipoDeProjetoId) return <Aviso>Nenhum projeto encontrado com estes filtros.</Aviso>;
      if (!ehAdministrador) return <Aviso>Você não é gerente de nenhum projeto ativo.</Aviso>;
      return <Aviso>Nenhum projeto ativo ainda. <Link to="/projetos">Cadastrar projeto</Link></Aviso>;
    }

    if (matriz.colaboradores.length === 0) {
      return (
        <Aviso>
          {busca || parceiroId ? 'Nenhum colaborador encontrado com estes filtros.' : 'Nenhum membro ativo que aponta horas nesta organização.'}
        </Aviso>
      );
    }

    const porColaborador = visao === 'PorColaborador';
    const totalDeColunas = porColaborador ? matriz.projetos.length : matriz.colaboradores.length;

    if (totalDeColunas > LIMITE_DE_COLUNAS) {
      return (
        <Aviso>
          {porColaborador
            ? `São ${totalDeColunas} projetos, mais do que a matriz exibe de uma vez (${LIMITE_DE_COLUNAS}). Filtre por projeto ou tipo de projeto, ou use a visão por projeto.`
            : `São ${totalDeColunas} colaboradores, mais do que a matriz exibe de uma vez (${LIMITE_DE_COLUNAS}). Busque ou filtre por colaborador, ou use a visão por colaborador.`}
        </Aviso>
      );
    }

    return (
      <>
        {situacao !== 'todos' && (
          <p className="small text-muted mb-2">
            Mostrando só vínculos {situacao}. Uma célula vazia pode ter um vínculo {situacao === 'ativos' ? 'inativo' : 'ativo'}.
          </p>
        )}
        <MatrizVinculos matriz={matriz} visao={visao} />
        <Paginacao
          pagina={pagina}
          tamanho={LINHAS_POR_PAGINA}
          total={matriz.totalDeLinhas}
          rotulo={porColaborador ? 'colaboradores' : 'projetos'}
          onMudar={setPagina}
        />
      </>
    );
  }

  return (
    <div className="card p-3 p-md-4 border-0 shadow-sm">
      {!ehAdministrador && <p className="text-muted small mb-3">Vínculos dos projetos em que você é gerente.</p>}

      <FiltrosVinculos filtros={filtros} onFiltrosChange={alterarFiltros} visao={visao} onVisaoChange={alterarVisao} opcoes={opcoes} />

      {consulta.estado === 'carregando' && <Spinner bloco rotulo="Carregando vínculos..." />}
      {consulta.estado === 'erro' && (
        <div className="alert alert-danger d-flex flex-wrap align-items-center justify-content-between gap-2 mb-0" role="alert">
          {consulta.mensagem}
          <Button type="button" variant="danger" className="btn-sm" onClick={() => setTentativa((atual) => atual + 1)}>Tentar de novo</Button>
        </div>
      )}
      {consulta.estado === 'pronta' && renderizarMatriz(consulta.matriz)}
    </div>
  );
}

function Aviso({ children }: { children: ReactNode }) {
  return <p className="text-muted text-center py-4 mb-0">{children}</p>;
}
