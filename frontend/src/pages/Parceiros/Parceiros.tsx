import { useCallback, useEffect, useState } from 'react';

import { ParceiroForm } from './components/ParceiroForm/ParceiroForm';
import type { ParceiroFormValues } from './components/ParceiroForm/ParceiroForm';

import { ParceirosList } from './components/ParceirosList/ParceirosList';

import { ConviteParceiroForm } from './components/ConviteParceiroForm/ConviteParceiroForm';
import {
  ConvitesParceirosList,
  type ConviteParceiro as ConviteParceiroListItem,
} from './components/ConvitesParceirosList/ConvitesParceirosList';

import { parceirosService } from '../../shared/services/parceirosService';
import { organizacoesService } from '../../shared/services/organizacoesService';
import { projetosService } from '../../shared/services/projetosService';
import { convitesParceirosService } from '../../shared/services/convitesParceirosService';

import type { Parceiro } from '../../shared/types/Parceiro';
import type { Projeto } from '../../shared/types/Projeto';

import { FiltroToolbar } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';

import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';

export function Parceiros() {
  const { usuario } = useAuth();
  const ehAdminGeral = usuario?.perfil === 'AdminGeral';

  const { mostrarSucesso, mostrarErro } = useToast();

  // Parceiros
  const [parceiros, setParceiros] = useState<Parceiro[]>([]);
  const [organizacoes, setOrganizacoes] = useState<
    Record<string, string> | undefined
  >(undefined);

  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const buscaDebounced = useDebouncedValue(busca);

  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);

  const [mostrarForm, setMostrarForm] = useState(false);
  const [parceiroEmEdicao, setParceiroEmEdicao] =
    useState<Parceiro | null>(null);
  const [parceiroParaAlternar, setParceiroParaAlternar] =
    useState<Parceiro | null>(null);

  // Convites
  const [mostrarConvite, setMostrarConvite] = useState(false);
  const [projetos, setProjetos] = useState<Projeto[]>([]);
  const [convites, setConvites] = useState<ConviteParceiroListItem[]>([]);

  const [carregandoConvites, setCarregandoConvites] = useState(false);
  const [enviandoConvite, setEnviandoConvite] = useState(false);
  const [reenviandoId, setReenviandoId] = useState<string | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);

    try {
      const resultado = await parceirosService.search({
        busca: buscaDebounced || undefined,
        ativo: statusParaAtivo(status),
      });

      setParceiros(resultado);
    } catch {
      mostrarErro('Não foi possível carregar os parceiros.');
    } finally {
      setCarregando(false);
    }
  }, [buscaDebounced, status, mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  useEffect(() => {
    if (!ehAdminGeral) return;

    organizacoesService
      .list()
      .then((lista) =>
        setOrganizacoes(
          Object.fromEntries(lista.map((org) => [org.id, org.nome])),
        ),
      )
      .catch(() => setOrganizacoes({}));
  }, [ehAdminGeral]);

  async function carregarConvites() {
    setCarregandoConvites(true);

    try {
      const resultado = await convitesParceirosService.listar();

      const convitesFormatados: ConviteParceiroListItem[] = resultado.map(
        (convite) => ({
          id: convite.id,
          email: convite.email,
          projeto: `${convite.projetoNome} (${convite.codigoProjeto})`,
          dataEnvio: new Date(convite.dataEnvio).toLocaleDateString('pt-BR'),
          status:
            convite.status === 'CadastroConcluido'
              ? 'Cadastro Concluído'
              : convite.status,
        }),
      );

      setConvites(convitesFormatados);
    } catch {
      mostrarErro('Não foi possível carregar os convites.');
    } finally {
      setCarregandoConvites(false);
    }
  }

  async function abrirConvite() {
    setMostrarForm(false);
    setParceiroEmEdicao(null);

    try {
      const projetosAtivos = await projetosService.search({
        ativo: true,
      });

      setProjetos(projetosAtivos);
      await carregarConvites();

      setMostrarConvite(true);
    } catch {
      mostrarErro('Não foi possível carregar os projetos disponíveis.');
    }
  }

  function fecharConvite() {
    setMostrarConvite(false);
  }

  async function enviarConvite(projetoId: string, email: string) {
    setEnviandoConvite(true);

    try {
      await convitesParceirosService.enviar({
        projetoId,
        email,
      });

      mostrarSucesso('Convite enviado com sucesso.');

      await carregarConvites();
      setMostrarConvite(false);
    } catch {
      mostrarErro(
        'Não foi possível enviar o convite. Verifique o projeto e o e-mail informado.',
      );
    } finally {
      setEnviandoConvite(false);
    }
  }

  async function reenviarConvite(convite: ConviteParceiroListItem) {
    setReenviandoId(convite.id);

    try {
      await convitesParceirosService.reenviar(convite.id);

      mostrarSucesso('Convite reenviado com sucesso.');

      await carregarConvites();
    } catch {
      mostrarErro('Não foi possível reenviar o convite.');
    } finally {
      setReenviandoId(null);
    }
  }

  function abrirNovo() {
    setParceiroEmEdicao(null);
    setMostrarConvite(false);
    setMostrarForm(true);
  }

  function abrirEdicao(parceiro: Parceiro) {
    setParceiroEmEdicao(parceiro);
    setMostrarConvite(false);
    setMostrarForm(true);
  }

  function fecharForm() {
    setMostrarForm(false);
    setParceiroEmEdicao(null);
  }

  async function salvar(values: ParceiroFormValues) {
    setSalvando(true);

    try {
      if (parceiroEmEdicao) {
        await parceirosService.update(parceiroEmEdicao.id, values);
        mostrarSucesso('Parceiro atualizado com sucesso.');
      } else {
        await parceirosService.create(values);
        mostrarSucesso('Parceiro cadastrado com sucesso.');
      }

      fecharForm();
      await carregar();
    } catch {
      mostrarErro(
        'Não foi possível salvar o parceiro. Verifique os dados informados.',
      );
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAlternarStatus() {
    if (!parceiroParaAlternar) return;

    setSalvando(true);

    try {
      if (parceiroParaAlternar.ativo) {
        await parceirosService.inativar(parceiroParaAlternar.id);
        mostrarSucesso('Parceiro inativado.');
      } else {
        await parceirosService.ativar(parceiroParaAlternar.id);
        mostrarSucesso('Parceiro ativado.');
      }

      setParceiroParaAlternar(null);
      await carregar();
    } catch {
      mostrarErro('Não foi possível alterar o status do parceiro.');
    } finally {
      setSalvando(false);
    }
  }

  if (mostrarForm) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">
          {parceiroEmEdicao ? 'Editar Parceiro' : 'Novo Parceiro'}
        </h2>

        <ParceiroForm
          valoresIniciais={parceiroEmEdicao ?? undefined}
          salvando={salvando}
          onSubmit={salvar}
          onCancelar={fecharForm}
        />
      </div>
    );
  }

  if (mostrarConvite) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <div className="d-flex justify-content-between align-items-center mb-3">
          <h2 className="h5 mb-0">Convidar Parceiro</h2>
        </div>

        <ConviteParceiroForm
          projetos={projetos}
          enviando={enviandoConvite}
          onSubmit={enviarConvite}
          onCancelar={fecharConvite}
        />

        <hr className="my-4" />

        <h3 className="h6 mb-3">Convites Enviados</h3>

        {carregandoConvites ? (
          <Spinner bloco rotulo="Carregando convites..." />
        ) : (
          <ConvitesParceirosList
            convites={convites}
            reenviandoId={reenviandoId}
            onReenviar={reenviarConvite}
          />
        )}
      </div>
    );
  }

  return (
    <>
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <div className="d-flex justify-content-between align-items-center mb-3">
          <h2 className="h5 mb-0">Parceiros</h2>

          <button
            type="button"
            className="btn btn-primary"
            onClick={abrirConvite}
          >
            Convidar Parceiro
          </button>
        </div>

        <FiltroToolbar
          busca={busca}
          onBuscaChange={setBusca}
          status={status}
          onStatusChange={setStatus}
          onNovo={abrirNovo}
          novoLabel="Novo Parceiro"
          buscaPlaceholder="Buscar por nome..."
        />

        {carregando ? (
          <Spinner bloco rotulo="Carregando parceiros..." />
        ) : (
          <ParceirosList
            parceiros={parceiros}
            organizacoes={organizacoes}
            onEditar={abrirEdicao}
            onAtivar={setParceiroParaAlternar}
            onInativar={setParceiroParaAlternar}
          />
        )}
      </div>

      <ConfirmDialog
        aberto={parceiroParaAlternar !== null}
        titulo={
          parceiroParaAlternar?.ativo
            ? 'Inativar parceiro'
            : 'Ativar parceiro'
        }
        mensagem={
          parceiroParaAlternar?.ativo
            ? `O parceiro "${parceiroParaAlternar?.nome}" não poderá mais apontar horas. Deseja continuar?`
            : `O parceiro "${parceiroParaAlternar?.nome}" voltará a ficar disponível. Deseja continuar?`
        }
        textoConfirmar={
          parceiroParaAlternar?.ativo ? 'Inativar' : 'Ativar'
        }
        perigoso={parceiroParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setParceiroParaAlternar(null)}
      />
    </>
  );
}