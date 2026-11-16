import { useCallback, useEffect, useMemo, useState } from 'react';
import { isAxiosError } from 'axios';
import { FiPlus } from 'react-icons/fi';
import { TipoGerenteModal } from './components/TipoGerenteModal/TipoGerenteModal';
import { erroDoCampoNome } from './tipoGerenteValidacao';
import type { DadosTipoGerente } from './components/TipoGerenteModal/TipoGerenteModal';
import { TiposGerenteList } from './components/TiposGerenteList/TiposGerenteList';
import { tiposGerenteService } from '../../../shared/services/tiposGerenteService';
import type { TipoGerente } from '../../../shared/types/Configuracao';
import { FiltroToolbar } from '../../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog/ConfirmDialog';
import { Button } from '../../../shared/components/Button/Button';
import { Spinner } from '../../../shared/components/Spinner/Spinner';
import { statusParaAtivo } from '../../../shared/utils/filtroStatus';
import { mensagemDeErro } from '../../../shared/utils/erroApi';
import { useToast } from '../../../shared/context/ToastContext';

type Acao = { tipo: TipoGerente; tipoAcao: 'ativar' | 'inativar' | 'excluir'; mensagem?: string };

/** Configurações > Tipos de Gerente (US-03A). Só o Administrador chega aqui (rota protegida). */
export function TiposGerente() {
  const { mostrarSucesso, mostrarErro } = useToast();
  const [tipos, setTipos] = useState<TipoGerente[]>([]);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [modalAberto, setModalAberto] = useState(false);
  const [tipoEmEdicao, setTipoEmEdicao] = useState<TipoGerente | null>(null);
  const [erroNome, setErroNome] = useState<string | undefined>();
  const [acao, setAcao] = useState<Acao | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setTipos(await tiposGerenteService.listar({ ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar os tipos de gerente.');
    } finally {
      setCarregando(false);
    }
  }, [status, mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  const visiveis = useMemo(() => {
    const termo = busca.trim().toLowerCase();
    return termo ? tipos.filter((tipo) => tipo.nome.toLowerCase().includes(termo)) : tipos;
  }, [tipos, busca]);

  function abrirNovo() {
    setTipoEmEdicao(null);
    setErroNome(undefined);
    setModalAberto(true);
  }

  function abrirEdicao(tipo: TipoGerente) {
    setTipoEmEdicao(tipo);
    setErroNome(undefined);
    setModalAberto(true);
  }

  function fecharModal() {
    setModalAberto(false);
    setTipoEmEdicao(null);
    setErroNome(undefined);
  }

  async function salvar(dados: DadosTipoGerente) {
    setSalvando(true);
    setErroNome(undefined);
    try {
      const salvo = tipoEmEdicao
        ? await tiposGerenteService.update(tipoEmEdicao.id, { nome: dados.nome })
        : await tiposGerenteService.create({ nome: dados.nome });

      if (salvo.ativo !== dados.ativo) {
        if (dados.ativo) await tiposGerenteService.ativar(salvo.id);
        else await tiposGerenteService.inativar(salvo.id);
      }

      mostrarSucesso(tipoEmEdicao ? 'Tipo de gerente atualizado com sucesso.' : 'Tipo de gerente cadastrado com sucesso.');
      fecharModal();
      await carregar();
    } catch (erro) {
      const doCampo = erroDoCampoNome(erro);
      if (doCampo) setErroNome(doCampo);
      else mostrarErro(mensagemDeErro(erro, 'Não foi possível salvar o tipo de gerente.'));
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAcao() {
    if (!acao) return;

    const { tipo, tipoAcao } = acao;
    setSalvando(true);
    try {
      if (tipoAcao === 'excluir') {
        await tiposGerenteService.excluir(tipo.id);
        mostrarSucesso('Tipo de gerente excluído.');
      } else if (tipoAcao === 'inativar') {
        await tiposGerenteService.inativar(tipo.id);
        mostrarSucesso('Tipo de gerente inativado.');
      } else {
        await tiposGerenteService.ativar(tipo.id);
        mostrarSucesso('Tipo de gerente ativado.');
      }
      setAcao(null);
      await carregar();
    } catch (erro) {
      const mensagem = mensagemDeErro(erro, 'Não foi possível concluir a ação.');

      // Tipo em uso não pode ser excluído: oferece inativar no lugar.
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
        <h2 className="h5 mb-3">Tipos de Gerente</h2>

        {!semNenhum && (
          <FiltroToolbar
            busca={busca}
            onBuscaChange={setBusca}
            status={status}
            onStatusChange={setStatus}
            onNovo={abrirNovo}
            novoLabel="Novo tipo de gerente"
            buscaPlaceholder="Buscar por nome..."
          />
        )}

        {carregando ? (
          <Spinner bloco rotulo="Carregando tipos de gerente..." />
        ) : semNenhum ? (
          <div className="text-center py-4">
            <p className="text-muted">Nenhum tipo de gerente ainda. Cadastre o primeiro.</p>
            <Button type="button" onClick={abrirNovo} className="d-inline-flex align-items-center gap-2">
              <FiPlus aria-hidden="true" /> Novo tipo de gerente
            </Button>
          </div>
        ) : visiveis.length === 0 ? (
          <p className="text-muted text-center py-4 mb-0">Nenhum tipo de gerente encontrado.</p>
        ) : (
          <TiposGerenteList
            tipos={visiveis}
            onEditar={abrirEdicao}
            onAlternarStatus={(tipo) => setAcao({ tipo, tipoAcao: tipo.ativo ? 'inativar' : 'ativar' })}
            onExcluir={(tipo) => setAcao({ tipo, tipoAcao: 'excluir' })}
          />
        )}
      </div>

      {modalAberto && (
        <TipoGerenteModal
          tipo={tipoEmEdicao}
          salvando={salvando}
          erroNome={erroNome}
          onSalvar={salvar}
          onCancelar={fecharModal}
        />
      )}

      <ConfirmDialog
        aberto={acao !== null}
        titulo={
          acao?.tipoAcao === 'excluir' ? 'Excluir tipo de gerente'
            : acao?.tipoAcao === 'inativar' ? 'Inativar tipo de gerente'
              : 'Ativar tipo de gerente'
        }
        mensagem={
          acao?.mensagem
            ?? (acao?.tipoAcao === 'excluir'
              ? `Excluir o tipo "${acao.tipo.nome}"? Esta ação não pode ser desfeita.`
              : acao?.tipoAcao === 'inativar'
                ? `O tipo "${acao.tipo.nome}" deixará de aparecer para novos vínculos e novos projetos. Os projetos existentes mantêm o histórico.`
                : `O tipo "${acao?.tipo.nome}" voltará a aparecer para novos vínculos e novos projetos.`)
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
