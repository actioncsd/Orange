import { useCallback, useEffect, useState } from 'react';
import { MembrosList } from './components/MembrosList/MembrosList';
import { MembroForm } from './components/MembroForm/MembroForm';
import { ConviteForm } from '../../shared/components/ConviteForm/ConviteForm';
import type { ParceiroLegadoDoConvite } from '../../shared/components/ConviteForm/ConviteForm';
import { ConvitesList } from '../../shared/components/ConvitesList/ConvitesList';
import { FiltroToolbar } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { equipeService } from '../../shared/services/equipeService';
import { projetosService } from '../../shared/services/projetosService';
import { convitesService } from '../../shared/services/convitesService';
import type { AtualizarMembroInput, MembroEquipe } from '../../shared/types/Equipe';
import type { Projeto } from '../../shared/types/Projeto';
import type { Convite, EnviarConviteInput } from '../../shared/types/Convite';
import { mensagemDeErro } from '../../shared/utils/erroApi';
import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';

type Modo = { tipo: 'lista' } | { tipo: 'edicao'; membro: MembroEquipe } | { tipo: 'convite'; legado?: ParceiroLegadoDoConvite };

/** Equipe da organização ativa: condições de cada membro, acesso ativo/inativo e convites pendentes. */
export function Equipe() {
  const { usuario, recarregarSessao } = useAuth();
  const { mostrarSucesso, mostrarErro } = useToast();

  const [membros, setMembros] = useState<MembroEquipe[]>([]);
  const [convites, setConvites] = useState<Convite[]>([]);
  const [projetos, setProjetos] = useState<Projeto[]>([]);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const buscaDebounced = useDebouncedValue(busca);

  const [modo, setModo] = useState<Modo>({ tipo: 'lista' });
  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [processandoConviteId, setProcessandoConviteId] = useState<string | null>(null);
  const [membroParaAlternar, setMembroParaAlternar] = useState<MembroEquipe | null>(null);

  const carregarMembros = useCallback(async () => {
    setCarregando(true);
    try {
      setMembros(await equipeService.listar({ busca: buscaDebounced || undefined, ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar a equipe.');
    } finally {
      setCarregando(false);
    }
  }, [buscaDebounced, status, mostrarErro]);

  const carregarConvites = useCallback(async () => {
    try {
      setConvites(await convitesService.listar({ apenasPendentes: true }));
    } catch {
      mostrarErro('Não foi possível carregar os convites pendentes.');
    }
  }, [mostrarErro]);

  useEffect(() => {
    carregarMembros();
  }, [carregarMembros]);

  useEffect(() => {
    carregarConvites();
  }, [carregarConvites]);

  async function abrirConvite(legado?: MembroEquipe) {
    try {
      setProjetos(await projetosService.search({ ativo: true }));
    } catch {
      setProjetos([]);
    }

    setModo({
      tipo: 'convite',
      legado: legado && {
        id: legado.id, nome: legado.nome, funcao: legado.funcao, tipoContrato: legado.tipoContrato, custoHora: legado.custoHora,
      },
    });
  }

  async function enviarConvite(values: EnviarConviteInput) {
    setSalvando(true);
    try {
      const resultado = await convitesService.enviar(values);
      mostrarSucesso(resultado.mensagem);
      setModo({ tipo: 'lista' });
      await Promise.all([carregarConvites(), carregarMembros()]);
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível enviar o convite.'));
    } finally {
      setSalvando(false);
    }
  }

  async function salvarMembro(membro: MembroEquipe, values: AtualizarMembroInput) {
    setSalvando(true);
    try {
      await equipeService.atualizar(membro.id, values);
      mostrarSucesso('Membro atualizado.');
      setModo({ tipo: 'lista' });

      // Mudar o próprio perfil reabre a sessão no servidor: o menu e as rotas precisam refletir as novas permissões.
      if (membro.id === usuario?.parceiroId && values.perfil !== membro.perfil) {
        await recarregarSessao();
        return;
      }

      await carregarMembros();
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível atualizar o membro.'));
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAlternarStatus() {
    if (!membroParaAlternar) return;

    setSalvando(true);
    try {
      if (membroParaAlternar.ativo) {
        await equipeService.inativar(membroParaAlternar.id);
        mostrarSucesso(`${membroParaAlternar.nome} não acessa mais esta organização.`);
      } else {
        await equipeService.ativar(membroParaAlternar.id);
        mostrarSucesso(`${membroParaAlternar.nome} voltou a acessar esta organização.`);
      }
      setMembroParaAlternar(null);
      await carregarMembros();
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível alterar o status do membro.'));
    } finally {
      setSalvando(false);
    }
  }

  async function processarConvite(convite: Convite, acao: 'reenviar' | 'cancelar') {
    setProcessandoConviteId(convite.id);
    try {
      if (acao === 'reenviar') {
        await convitesService.reenviar(convite.id);
        mostrarSucesso('Convite reenviado.');
      } else {
        await convitesService.cancelar(convite.id);
        mostrarSucesso('Convite cancelado. O link enviado deixa de funcionar.');
      }
      await carregarConvites();
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível atualizar o convite.'));
    } finally {
      setProcessandoConviteId(null);
    }
  }

  if (modo.tipo === 'edicao') {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">Editar membro</h2>
        <MembroForm
          membro={modo.membro}
          salvando={salvando}
          onSubmit={(values) => salvarMembro(modo.membro, values)}
          onCancelar={() => setModo({ tipo: 'lista' })}
        />
      </div>
    );
  }

  if (modo.tipo === 'convite') {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">Convidar pessoa</h2>
        <ConviteForm
          projetos={projetos}
          parceiroLegado={modo.legado}
          enviando={salvando}
          onSubmit={enviarConvite}
          onCancelar={() => setModo({ tipo: 'lista' })}
        />
      </div>
    );
  }

  return (
    <div className="d-flex flex-column gap-4">
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <FiltroToolbar
          busca={busca}
          onBuscaChange={setBusca}
          status={status}
          onStatusChange={setStatus}
          onNovo={() => abrirConvite()}
          novoLabel="Convidar pessoa"
          buscaPlaceholder="Buscar por nome ou e-mail..."
        />

        {carregando ? (
          <Spinner bloco rotulo="Carregando equipe..." />
        ) : (
          <MembrosList
            membros={membros}
            parceiroIdLogado={usuario?.parceiroId}
            onEditar={(membro) => setModo({ tipo: 'edicao', membro })}
            onAlternarStatus={setMembroParaAlternar}
            onConvidar={abrirConvite}
          />
        )}
      </div>

      <section className="card p-3 p-md-4 border-0 shadow-sm" aria-label="Convites pendentes">
        <h2 className="h6 mb-3">Convites pendentes</h2>
        <ConvitesList
          convites={convites}
          processandoId={processandoConviteId}
          onReenviar={(convite) => processarConvite(convite, 'reenviar')}
          onCancelar={(convite) => processarConvite(convite, 'cancelar')}
        />
      </section>

      <ConfirmDialog
        aberto={membroParaAlternar !== null}
        titulo={membroParaAlternar?.ativo ? 'Inativar membro' : 'Ativar membro'}
        mensagem={membroParaAlternar?.ativo
          ? `${membroParaAlternar?.nome} perde o acesso a esta organização (as outras organizações da pessoa não são afetadas). Deseja continuar?`
          : `${membroParaAlternar?.nome} volta a acessar esta organização. Deseja continuar?`}
        textoConfirmar={membroParaAlternar?.ativo ? 'Inativar' : 'Ativar'}
        perigoso={membroParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setMembroParaAlternar(null)}
      />
    </div>
  );
}
