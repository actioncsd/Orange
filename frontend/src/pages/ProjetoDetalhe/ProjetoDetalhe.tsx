import { Fragment, useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { FiArrowLeft } from 'react-icons/fi';
import { EquipeProjeto } from './components/EquipeProjeto/EquipeProjeto';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { projetosService } from '../../shared/services/projetosService';
import type { AlocacaoEquipe } from '../../shared/types/Equipe';
import type { ProjetoDetalhe as ProjetoDetalheType } from '../../shared/types/Projeto';
import { mensagemDeErro } from '../../shared/utils/erroApi';
import { baixarArquivo } from '../../shared/utils/baixarArquivo';
import { formatarHoras, formatarMoeda, formatarTamanhoDeArquivo } from '../../shared/utils/formatters';
import { useToast } from '../../shared/context/ToastContext';

type Aba = 'equipe' | 'visao-geral';

const ABAS: { id: Aba; rotulo: string }[] = [
  { id: 'equipe', rotulo: 'Equipe' },
  { id: 'visao-geral', rotulo: 'Visão geral' },
];

export function ProjetoDetalhe() {
  const { id = '' } = useParams();
  const { mostrarErro } = useToast();
  const [projeto, setProjeto] = useState<ProjetoDetalheType | null>(null);
  const [equipe, setEquipe] = useState<AlocacaoEquipe[]>([]);
  const [erro, setErro] = useState<string | null>(null);
  const [carregandoEquipe, setCarregandoEquipe] = useState(true);
  const [aba, setAba] = useState<Aba>('equipe');
  const [baixandoProposta, setBaixandoProposta] = useState(false);

  const carregarEquipe = useCallback(async () => {
    setCarregandoEquipe(true);
    try {
      setEquipe(await projetosService.listarEquipe(id));
    } catch {
      mostrarErro('Não foi possível carregar a equipe do projeto.');
    } finally {
      setCarregandoEquipe(false);
    }
  }, [id, mostrarErro]);

  useEffect(() => {
    let ativo = true;

    projetosService.obter(id)
      .then((resultado) => {
        if (!ativo) return;
        setProjeto(resultado);
        carregarEquipe();
      })
      .catch((falha) => {
        if (ativo) setErro(mensagemDeErro(falha, 'Projeto não encontrado.'));
      });

    return () => {
      ativo = false;
    };
  }, [id, carregarEquipe]);

  if (erro) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <p className="mb-3" role="alert">{erro}</p>
        <Link to="/projetos" className="btn btn-outline-secondary align-self-start">Voltar para Projetos</Link>
      </div>
    );
  }

  if (!projeto) return <Spinner bloco rotulo="Carregando projeto..." />;

  async function baixarProposta() {
    if (!projeto?.arquivoProposta) return;

    setBaixandoProposta(true);
    try {
      baixarArquivo(await projetosService.baixarProposta(projeto.id), projeto.arquivoProposta.nome);
    } catch (falha) {
      mostrarErro(mensagemDeErro(falha, 'Não foi possível baixar a proposta.'));
    } finally {
      setBaixandoProposta(false);
    }
  }

  const alocacoesAtivas = equipe.filter((alocacao) => alocacao.ativo);
  const horasPlanejadas = alocacoesAtivas.reduce((total, alocacao) => total + alocacao.quantidadeHorasParceiro, 0);
  const horasApontadas = equipe.reduce((total, alocacao) => total + alocacao.horasApontadas, 0);
  const custoPlanejadoEquipe = alocacoesAtivas.reduce((total, alocacao) => total + alocacao.custoParceiroProjeto, 0);
  // Projetos antigos podem não ter a lista de gerentes por tipo; nesse caso mostra o gerente principal.
  const gerentes = projeto.gerentes.length > 0
    ? projeto.gerentes
    : [{ tipoGerenteId: '', tipoGerenteNome: 'Gerente', parceiroId: projeto.gerenteResponsavelId, parceiroNome: projeto.gerenteNome, obrigatorio: true }];

  return (
    <div className="d-flex flex-column gap-3">
      <div>
        <Link to="/projetos" className="small text-decoration-none d-inline-flex align-items-center gap-1 mb-2">
          <FiArrowLeft aria-hidden="true" /> Projetos
        </Link>
        <div className="d-flex flex-wrap align-items-center gap-2">
          <h2 className="h4 mb-0">{projeto.codigoProjeto} — {projeto.nome}</h2>
          <span className={`badge ${projeto.ativo ? 'text-bg-success' : 'text-bg-secondary'}`}>{projeto.ativo ? 'Ativo' : 'Inativo'}</span>
        </div>
        <p className="text-muted small mb-0">
          Cliente {projeto.contaNome} · {projeto.tipoProjeto}
          {gerentes.map((g) => ` · ${g.tipoGerenteNome}: ${g.parceiroNome}`).join('')}
        </p>
      </div>

      <div className="card border-0 shadow-sm">
        <div className="card-header bg-transparent">
          <ul className="nav nav-tabs card-header-tabs" role="tablist">
            {ABAS.map((opcao) => (
              <li className="nav-item" key={opcao.id} role="presentation">
                <button
                  type="button"
                  role="tab"
                  id={`aba-${opcao.id}`}
                  aria-selected={aba === opcao.id}
                  aria-controls={`painel-${opcao.id}`}
                  className={`nav-link ${aba === opcao.id ? 'active' : ''}`}
                  onClick={() => setAba(opcao.id)}
                >
                  {opcao.rotulo}
                </button>
              </li>
            ))}
          </ul>
        </div>

        <div className="card-body p-3 p-md-4" role="tabpanel" id={`painel-${aba}`} aria-labelledby={`aba-${aba}`}>
          {aba === 'equipe' ? (
            <EquipeProjeto projeto={projeto} equipe={equipe} carregando={carregandoEquipe} onEquipeAlterada={carregarEquipe} />
          ) : (
            <dl className="row mb-0">
              <dt className="col-sm-5 col-lg-3">Tipo</dt>
              <dd className="col-sm-7 col-lg-9">{projeto.tipoProjeto}</dd>
              {projeto.descricao && (
                <>
                  <dt className="col-sm-5 col-lg-3">Descrição</dt>
                  <dd className="col-sm-7 col-lg-9">{projeto.descricao}</dd>
                </>
              )}
              {gerentes.map((g) => (
                <Fragment key={g.tipoGerenteId || 'principal'}>
                  <dt className="col-sm-5 col-lg-3">{g.tipoGerenteNome}</dt>
                  <dd className="col-sm-7 col-lg-9">{g.parceiroNome}</dd>
                </Fragment>
              ))}
              {projeto.controlaCustoEVenda && (
                <>
                  <dt className="col-sm-5 col-lg-3">Valor de venda</dt>
                  <dd className="col-sm-7 col-lg-9">{formatarMoeda(projeto.valorVenda)}</dd>
                  <dt className="col-sm-5 col-lg-3">Custo comercial planejado</dt>
                  <dd className="col-sm-7 col-lg-9">{formatarMoeda(projeto.custoComercialPlanejado)}</dd>
                  <dt className="col-sm-5 col-lg-3">Impostos</dt>
                  <dd className="col-sm-7 col-lg-9">{formatarMoeda(projeto.impostos)}</dd>
                  <dt className="col-sm-5 col-lg-3">Margem planejada</dt>
                  <dd className="col-sm-7 col-lg-9">{formatarMoeda(projeto.margemPlanejada)}</dd>
                </>
              )}
              <dt className="col-sm-5 col-lg-3">Código da proposta</dt>
              <dd className="col-sm-7 col-lg-9">{projeto.codigoProposta || '—'}</dd>
              <dt className="col-sm-5 col-lg-3">Arquivo da proposta</dt>
              <dd className="col-sm-7 col-lg-9">
                {projeto.arquivoProposta ? (
                  <span className="d-inline-flex flex-wrap align-items-center gap-2">
                    {projeto.arquivoProposta.nome} · {formatarTamanhoDeArquivo(projeto.arquivoProposta.tamanho)}
                    <button
                      type="button" className="btn btn-outline-secondary btn-sm" onClick={baixarProposta}
                      disabled={baixandoProposta} aria-label={`Baixar ${projeto.arquivoProposta.nome}`}
                    >
                      {baixandoProposta ? 'Baixando...' : 'Baixar'}
                    </button>
                  </span>
                ) : 'Sem arquivo'}
              </dd>
              <dt className="col-sm-5 col-lg-3">Custo planejado da equipe</dt>
              <dd className="col-sm-7 col-lg-9">{formatarMoeda(custoPlanejadoEquipe)}</dd>
              <dt className="col-sm-5 col-lg-3">Horas (apontadas / planejadas)</dt>
              <dd className="col-sm-7 col-lg-9 mb-0">{formatarHoras(horasApontadas)} / {formatarHoras(horasPlanejadas)}</dd>
            </dl>
          )}
        </div>
      </div>
    </div>
  );
}
