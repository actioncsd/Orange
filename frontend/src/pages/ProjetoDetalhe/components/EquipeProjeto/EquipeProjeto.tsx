import { useCallback, useEffect, useState } from 'react';
import { FiMail, FiUserPlus } from 'react-icons/fi';
import { AlocacoesList } from '../AlocacoesList/AlocacoesList';
import { AlocacaoForm } from '../AlocacaoForm/AlocacaoForm';
import { ConviteForm } from '../../../../shared/components/ConviteForm/ConviteForm';
import { ConvitesList } from '../../../../shared/components/ConvitesList/ConvitesList';
import { ConfirmDialog } from '../../../../shared/components/ConfirmDialog/ConfirmDialog';
import { Button } from '../../../../shared/components/Button/Button';
import { Spinner } from '../../../../shared/components/Spinner/Spinner';
import { projetosService } from '../../../../shared/services/projetosService';
import { convitesService } from '../../../../shared/services/convitesService';
import type { AdicionarNaEquipeInput, AlocacaoEquipe, MembroDisponivel } from '../../../../shared/types/Equipe';
import type { Convite, EnviarConviteInput } from '../../../../shared/types/Convite';
import type { ProjetoDetalhe } from '../../../../shared/types/Projeto';
import { mensagemDeErro } from '../../../../shared/utils/erroApi';
import { useToast } from '../../../../shared/context/ToastContext';
import { useAuth } from '../../../../shared/context/AuthContext';

type Modo = { tipo: 'lista' } | { tipo: 'alocar' } | { tipo: 'editar'; alocacao: AlocacaoEquipe } | { tipo: 'convidar' };

interface EquipeProjetoProps {
  projeto: ProjetoDetalhe;
  equipe: AlocacaoEquipe[];
  carregando: boolean;
  onEquipeAlterada: () => Promise<void>;
}

/** Quem trabalha no projeto: alocar membros da organização, convidar pessoas de fora e ajustar horas e custos. */
export function EquipeProjeto({ projeto, equipe, carregando, onEquipeAlterada }: EquipeProjetoProps) {
  const { usuario } = useAuth();
  const { mostrarSucesso, mostrarErro } = useToast();
  // O Gestor só convida Colaboradores; o Administrador escolhe o perfil.
  const perfisDoConvite = usuario?.perfil === 'Administrador' ? undefined : (['Colaborador'] as const);

  const [modo, setModo] = useState<Modo>({ tipo: 'lista' });
  const [disponiveis, setDisponiveis] = useState<MembroDisponivel[]>([]);
  const [convites, setConvites] = useState<Convite[]>([]);
  const [salvando, setSalvando] = useState(false);
  const [processandoConviteId, setProcessandoConviteId] = useState<string | null>(null);
  const [alocacaoParaAlternar, setAlocacaoParaAlternar] = useState<AlocacaoEquipe | null>(null);

  const carregarConvites = useCallback(async () => {
    try {
      setConvites(await convitesService.listar({ projetoId: projeto.id, apenasPendentes: true }));
    } catch {
      mostrarErro('Não foi possível carregar os convites pendentes do projeto.');
    }
  }, [projeto.id, mostrarErro]);

  useEffect(() => {
    carregarConvites();
  }, [carregarConvites]);

  async function abrirAlocacao() {
    try {
      setDisponiveis(await projetosService.listarDisponiveis(projeto.id));
      setModo({ tipo: 'alocar' });
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível carregar os membros da organização.'));
    }
  }

  async function executar(acao: () => Promise<unknown>, sucesso: string, falha: string) {
    setSalvando(true);
    try {
      await acao();
      mostrarSucesso(sucesso);
      setModo({ tipo: 'lista' });
      await onEquipeAlterada();
      return true;
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, falha));
      return false;
    } finally {
      setSalvando(false);
    }
  }

  function salvarAlocacao(values: AdicionarNaEquipeInput) {
    if (modo.tipo === 'editar') {
      const alteracao = { quantidadeHorasParceiro: values.quantidadeHorasParceiro, custoHoraParceiroEspecifico: values.custoHoraParceiroEspecifico };
      return executar(
        () => projetosService.atualizarAlocacao(projeto.id, modo.alocacao.id, alteracao),
        'Alocação atualizada.', 'Não foi possível atualizar a alocação.');
    }

    return executar(() => projetosService.adicionarNaEquipe(projeto.id, values), 'Pessoa alocada no projeto.', 'Não foi possível alocar a pessoa.');
  }

  async function enviarConvite(values: EnviarConviteInput) {
    setSalvando(true);
    try {
      // Se o e-mail já é de alguém da organização, a API aloca direto no projeto.
      const resultado = await convitesService.enviar(values);
      mostrarSucesso(resultado.mensagem);
      setModo({ tipo: 'lista' });
      await Promise.all([carregarConvites(), onEquipeAlterada()]);
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível enviar o convite.'));
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAlternarStatus() {
    if (!alocacaoParaAlternar) return;
    const alocacao = alocacaoParaAlternar;

    const ok = await executar(
      () => alocacao.ativo
        ? projetosService.inativarAlocacao(projeto.id, alocacao.id)
        : projetosService.ativarAlocacao(projeto.id, alocacao.id),
      alocacao.ativo ? `${alocacao.nome} não aponta mais neste projeto.` : `${alocacao.nome} voltou a apontar neste projeto.`,
      'Não foi possível alterar a alocação.');

    if (ok) setAlocacaoParaAlternar(null);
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

  if (modo.tipo === 'alocar' || modo.tipo === 'editar') {
    return (
      <div>
        <h3 className="h6 mb-3">{modo.tipo === 'editar' ? 'Editar alocação' : 'Alocar membro da organização'}</h3>
        <AlocacaoForm
          disponiveis={disponiveis}
          alocacao={modo.tipo === 'editar' ? modo.alocacao : undefined}
          salvando={salvando}
          onSubmit={salvarAlocacao}
          onCancelar={() => setModo({ tipo: 'lista' })}
        />
      </div>
    );
  }

  if (modo.tipo === 'convidar') {
    return (
      <div>
        <h3 className="h6 mb-3">Convidar pessoa para o projeto</h3>
        <ConviteForm
          projetoFixo={projeto}
          perfisPermitidos={perfisDoConvite}
          enviando={salvando}
          onSubmit={enviarConvite}
          onCancelar={() => setModo({ tipo: 'lista' })}
        />
      </div>
    );
  }

  return (
    <div className="d-flex flex-column gap-4">
      <div>
        <div className="d-flex flex-wrap justify-content-end gap-2 mb-3">
          <Button type="button" variant="ghost" onClick={abrirAlocacao} className="d-flex align-items-center gap-2">
            <FiUserPlus aria-hidden="true" /> Alocar membro
          </Button>
          <Button type="button" onClick={() => setModo({ tipo: 'convidar' })} className="d-flex align-items-center gap-2">
            <FiMail aria-hidden="true" /> Convidar por e-mail
          </Button>
        </div>

        {carregando
          ? <Spinner bloco rotulo="Carregando equipe..." />
          : <AlocacoesList alocacoes={equipe} onEditar={(alocacao) => setModo({ tipo: 'editar', alocacao })} onAlternarStatus={setAlocacaoParaAlternar} />}
      </div>

      <section aria-label="Convites pendentes do projeto">
        <h3 className="h6 mb-3">Convites pendentes</h3>
        <ConvitesList
          convites={convites}
          processandoId={processandoConviteId}
          onReenviar={(convite) => processarConvite(convite, 'reenviar')}
          onCancelar={(convite) => processarConvite(convite, 'cancelar')}
        />
      </section>

      <ConfirmDialog
        aberto={alocacaoParaAlternar !== null}
        titulo={alocacaoParaAlternar?.ativo ? 'Inativar alocação' : 'Ativar alocação'}
        mensagem={alocacaoParaAlternar?.ativo
          ? `${alocacaoParaAlternar?.nome} deixa de poder apontar horas neste projeto. As horas já apontadas continuam. Deseja continuar?`
          : `${alocacaoParaAlternar?.nome} volta a poder apontar horas neste projeto. Deseja continuar?`}
        textoConfirmar={alocacaoParaAlternar?.ativo ? 'Inativar' : 'Ativar'}
        perigoso={alocacaoParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setAlocacaoParaAlternar(null)}
      />
    </div>
  );
}
