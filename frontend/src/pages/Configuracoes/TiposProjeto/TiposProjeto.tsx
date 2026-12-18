import { useCallback, useEffect, useMemo, useState } from 'react';
import { isAxiosError } from 'axios';
import { FiPlus } from 'react-icons/fi';
import { TipoProjetoModal } from './components/TipoProjetoModal/TipoProjetoModal';
import type { DadosTipoProjeto } from './components/TipoProjetoModal/TipoProjetoModal';
import { TiposProjetoList } from './components/TiposProjetoList/TiposProjetoList';
import { errosDoServidor } from './tipoProjetoValidacao';
import type { ErrosTipoProjeto } from './tipoProjetoValidacao';
import { tiposProjetoService } from '../../../shared/services/tiposProjetoService';
import { tiposGerenteService } from '../../../shared/services/tiposGerenteService';
import type { TipoDeProjeto, TipoGerente } from '../../../shared/types/Configuracao';
import { FiltroToolbar } from '../../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog/ConfirmDialog';
import { Button } from '../../../shared/components/Button/Button';
import { Spinner } from '../../../shared/components/Spinner/Spinner';
import { statusParaAtivo } from '../../../shared/utils/filtroStatus';
import { mensagemDeErro } from '../../../shared/utils/erroApi';
import { useToast } from '../../../shared/context/ToastContext';

type Acao = { tipo: TipoDeProjeto; tipoAcao: 'ativar' | 'inativar' | 'excluir'; mensagem?: string };

const MSG_EM_USO = 'Este tipo de projeto está em uso e não pode ser excluído.';

/** Configurações > Tipos de Projeto (US-03B). Só o Administrador chega aqui (rota protegida). */
export function TiposProjeto() {
  const { mostrarSucesso, mostrarErro } = useToast();
  const [tipos, setTipos] = useState<TipoDeProjeto[]>([]);
  const [tiposGerente, setTiposGerente] = useState<TipoGerente[]>([]);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [modalAberto, setModalAberto] = useState(false);
  const [tipoEmEdicao, setTipoEmEdicao] = useState<TipoDeProjeto | null>(null);
  const [errosServidor, setErrosServidor] = useState<ErrosTipoProjeto | undefined>();
  const [acao, setAcao] = useState<Acao | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setTipos(await tiposProjetoService.listar({ ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar os tipos de projeto.');
    } finally {
      setCarregando(false);
    }
  }, [status, mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  const visiveis = useMemo(() => {
    const termo = busca.trim().toLowerCase();
    return termo
      ? tipos.filter((tipo) => tipo.nome.toLowerCase().includes(termo) || tipo.sigla.toLowerCase().includes(termo))
      : tipos;
  }, [tipos, busca]);

  /** Busca os tipos de gerente ao abrir o modal, para refletir o que foi cadastrado ou inativado há pouco. */
  async function abrirModal(tipo: TipoDeProjeto | null) {
    try {
      setTiposGerente(await tiposGerenteService.listar());
    } catch {
      mostrarErro('Não foi possível carregar os tipos de gerente.');
      return;
    }

    setTipoEmEdicao(tipo);
    setErrosServidor(undefined);
    setModalAberto(true);
  }

  function fecharModal() {
    setModalAberto(false);
    setTipoEmEdicao(null);
    setErrosServidor(undefined);
  }

  async function salvar(dados: DadosTipoProjeto) {
    setSalvando(true);
    setErrosServidor(undefined);
    try {
      const entrada = {
        nome: dados.nome, sigla: dados.sigla, controlaCustoEVenda: dados.controlaCustoEVenda, gerentes: dados.gerentes,
      };
      const salvo = tipoEmEdicao
        ? await tiposProjetoService.update(tipoEmEdicao.id, entrada)
        : await tiposProjetoService.create(entrada);

      if (salvo.ativo !== dados.ativo) {
        if (dados.ativo) await tiposProjetoService.ativar(salvo.id);
        else await tiposProjetoService.inativar(salvo.id);
      }

      mostrarSucesso(tipoEmEdicao ? 'Tipo de projeto atualizado com sucesso.' : 'Tipo de projeto cadastrado com sucesso.');
      fecharModal();
      await carregar();
    } catch (erro) {
      const doServidor = errosDoServidor(erro);
      if (Object.keys(doServidor).length > 0) setErrosServidor(doServidor);
      else mostrarErro(mensagemDeErro(erro, 'Não foi possível salvar o tipo de projeto.'));
    } finally {
      setSalvando(false);
    }
  }

  function pedirExclusao(tipo: TipoDeProjeto) {
    if (!tipo.possuiProjetos) {
      setAcao({ tipo, tipoAcao: 'excluir' });
    } else if (tipo.ativo) {
      // Em uso: não chama a exclusão, oferece inativar.
      setAcao({ tipo, tipoAcao: 'inativar', mensagem: `${MSG_EM_USO} Deseja inativá-lo?` });
    } else {
      mostrarErro(`${MSG_EM_USO} Ele já está inativo.`);
    }
  }

  async function confirmarAcao() {
    if (!acao) return;

    const { tipo, tipoAcao } = acao;
    setSalvando(true);
    try {
      if (tipoAcao === 'excluir') {
        await tiposProjetoService.excluir(tipo.id);
        mostrarSucesso('Tipo de projeto excluído.');
      } else if (tipoAcao === 'inativar') {
        await tiposProjetoService.inativar(tipo.id);
        mostrarSucesso('Tipo de projeto inativado.');
      } else {
        await tiposProjetoService.ativar(tipo.id);
        mostrarSucesso('Tipo de projeto ativado.');
      }
      setAcao(null);
      await carregar();
    } catch (erro) {
      const mensagem = mensagemDeErro(erro, 'Não foi possível concluir a ação.');

      // O servidor recusou a exclusão por uso: oferece inativar no lugar.
      if (tipoAcao === 'excluir' && tipo.ativo && isAxiosError(erro) && erro.response?.status === 400) {
        setAcao({ tipo, tipoAcao: 'inativar', mensagem: `${mensagem} Deseja inativá-lo?` });
      } else {
        setAcao(null);
        mostrarErro(mensagem);
      }
    } finally {
      setSalvando(false);
    }
  }

  const semNenhum = !carregando && tipos.length === 0 && !busca.trim() && status !== 'inativos';

  return (
    <>
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">Tipos de Projeto</h2>

        {!semNenhum && (
          <FiltroToolbar
            busca={busca}
            onBuscaChange={setBusca}
            status={status}
            onStatusChange={setStatus}
            onNovo={() => abrirModal(null)}
            novoLabel="Novo tipo de projeto"
            buscaPlaceholder="Buscar por nome ou sigla..."
          />
        )}

        {carregando ? (
          <Spinner bloco rotulo="Carregando tipos de projeto..." />
        ) : semNenhum ? (
          <div className="text-center py-4">
            <p className="text-muted">Nenhum tipo de projeto ainda. Cadastre o primeiro.</p>
            <Button type="button" onClick={() => abrirModal(null)} className="d-inline-flex align-items-center gap-2">
              <FiPlus aria-hidden="true" /> Novo tipo de projeto
            </Button>
          </div>
        ) : visiveis.length === 0 ? (
          <p className="text-muted text-center py-4 mb-0">Nenhum tipo de projeto encontrado.</p>
        ) : (
          <TiposProjetoList
            tipos={visiveis}
            onEditar={abrirModal}
            onAlternarStatus={(tipo) => setAcao({ tipo, tipoAcao: tipo.ativo ? 'inativar' : 'ativar' })}
            onExcluir={pedirExclusao}
          />
        )}
      </div>

      {modalAberto && (
        <TipoProjetoModal
          tipo={tipoEmEdicao}
          tiposGerente={tiposGerente}
          salvando={salvando}
          errosServidor={errosServidor}
          onSalvar={salvar}
          onCancelar={fecharModal}
        />
      )}

      <ConfirmDialog
        aberto={acao !== null}
        titulo={
          acao?.tipoAcao === 'excluir' ? 'Excluir tipo de projeto'
            : acao?.tipoAcao === 'inativar' ? 'Inativar tipo de projeto'
              : 'Ativar tipo de projeto'
        }
        mensagem={
          acao?.mensagem
            ?? (acao?.tipoAcao === 'excluir'
              ? `Excluir o tipo "${acao.tipo.nome}"? Esta ação não pode ser desfeita.`
              : acao?.tipoAcao === 'inativar'
                ? `O tipo "${acao.tipo.nome}" deixará de aparecer para novos projetos. Os projetos existentes continuam como estão.`
                : `O tipo "${acao?.tipo.nome}" voltará a aparecer para novos projetos.`)
        }
        textoConfirmar={acao?.tipoAcao === 'excluir' ? 'Excluir' : acao?.tipoAcao === 'inativar' ? 'Inativar' : 'Ativar'}
        perigoso={acao?.tipoAcao !== 'ativar'}
        carregando={salvando}
        onConfirmar={confirmarAcao}
        onCancelar={() => setAcao(null)}
      />
    </>
  );
}
