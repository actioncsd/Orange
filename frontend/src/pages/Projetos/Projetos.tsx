import { useCallback, useEffect, useState } from 'react';
import { ProjetoForm } from './components/ProjetoForm/ProjetoForm';
import { ProjetosList } from './components/ProjetosList/ProjetosList';
import { errosDoServidor } from './components/ProjetoForm/projetoValidacao';
import type { ErrosProjeto } from './components/ProjetoForm/projetoValidacao';
import { projetosService } from '../../shared/services/projetosService';
import type { AlteracaoDaProposta, CreateProjetoInput } from '../../shared/services/projetosService';
import { contasService } from '../../shared/services/contasService';
import { equipeService } from '../../shared/services/equipeService';
import { tiposProjetoService } from '../../shared/services/tiposProjetoService';
import type { Projeto, ProjetoDetalhe } from '../../shared/types/Projeto';
import type { Conta } from '../../shared/types/Conta';
import type { MembroEquipe } from '../../shared/types/Equipe';
import type { TipoDeProjeto } from '../../shared/types/Configuracao';
import { FiltroToolbar } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { mensagemDeErro } from '../../shared/utils/erroApi';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';

/** Administrador cadastra e mantém os projetos; o Gestor vê os projetos que gerencia e abre a equipe de cada um. */
export function Projetos() {
  const { usuario } = useAuth();
  const ehAdministrador = usuario?.perfil === 'Administrador';
  const { mostrarSucesso, mostrarErro } = useToast();
  const [projetos, setProjetos] = useState<Projeto[]>([]);
  const [contas, setContas] = useState<Conta[]>([]);
  const [gerentes, setGerentes] = useState<MembroEquipe[]>([]);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const buscaDebounced = useDebouncedValue(busca);

  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [mostrarForm, setMostrarForm] = useState(false);
  const [abrindoForm, setAbrindoForm] = useState(false);
  const [tipos, setTipos] = useState<TipoDeProjeto[]>([]);
  const [projetoEmEdicao, setProjetoEmEdicao] = useState<ProjetoDetalhe | null>(null);
  const [errosServidor, setErrosServidor] = useState<ErrosProjeto | undefined>();
  const [progressoProposta, setProgressoProposta] = useState<number | null>(null);
  const [projetoParaAlternar, setProjetoParaAlternar] = useState<Projeto | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setProjetos(await projetosService.search({ busca: buscaDebounced || undefined, ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar os projetos.');
    } finally {
      setCarregando(false);
    }
  }, [buscaDebounced, status, mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  useEffect(() => {
    if (!ehAdministrador) return;

    contasService.search({ ativo: true }).then(setContas).catch(() => setContas([]));
    equipeService.listar({ ativo: true })
      .then((lista) => setGerentes(lista.filter((membro) => membro.funcao === 'GerenteDeProjetos')))
      .catch(() => setGerentes([]));
  }, [ehAdministrador]);

  /**
   * Os tipos são buscados a cada abertura: o próximo código sugerido muda conforme outros projetos são salvos.
   * Na edição, o detalhe traz os gerentes do projeto (a lista traz só o principal).
   */
  async function abrirForm(projeto: Projeto | null) {
    setAbrindoForm(true);
    try {
      const [listaDeTipos, detalhe] = await Promise.all([
        tiposProjetoService.listar(),
        projeto ? projetosService.obter(projeto.id) : Promise.resolve(null),
      ]);
      setTipos(listaDeTipos);
      setProjetoEmEdicao(detalhe);
      setErrosServidor(undefined);
      setMostrarForm(true);
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível abrir o cadastro do projeto.'));
    } finally {
      setAbrindoForm(false);
    }
  }

  function fecharForm() {
    setMostrarForm(false);
    setProjetoEmEdicao(null);
    setErrosServidor(undefined);
  }

  /** Envia, substitui ou remove o arquivo da proposta de um projeto já salvo. */
  async function aplicarProposta(projetoId: string, proposta: AlteracaoDaProposta) {
    if (proposta.arquivo) {
      setProgressoProposta(0);
      await projetosService.enviarProposta(projetoId, proposta.arquivo, setProgressoProposta);
    } else if (proposta.remover) {
      await projetosService.removerProposta(projetoId);
    }
  }

  async function salvar(values: CreateProjetoInput, proposta: AlteracaoDaProposta) {
    const editando = projetoEmEdicao !== null;
    setSalvando(true);
    setErrosServidor(undefined);

    let projetoId: string;
    try {
      projetoId = editando
        ? (await projetosService.update(projetoEmEdicao.id, values)).id
        : (await projetosService.create(values)).id;
    } catch (erro) {
      const doServidor = errosDoServidor(erro);

      if (Object.keys(doServidor).length === 0) {
        mostrarErro(mensagemDeErro(erro, 'Não foi possível salvar o projeto. Verifique os dados informados.'));
      } else {
        // Código já usado por outro cadastro: recarrega os tipos para o formulário sugerir o próximo livre.
        if (doServidor.codigoProjeto && !editando) {
          await tiposProjetoService.listar().then(setTipos).catch(() => undefined);
        }
        setErrosServidor(doServidor);
      }
      setSalvando(false);
      return;
    }

    // O projeto já está salvo: uma falha no arquivo não desfaz o cadastro, só avisa para tentar de novo na edição.
    try {
      await aplicarProposta(projetoId, proposta);
      mostrarSucesso(editando ? 'Projeto atualizado com sucesso.' : 'Projeto cadastrado com sucesso.');
    } catch (erro) {
      mostrarErro(
        `${editando ? 'Projeto atualizado' : 'Projeto cadastrado'}, mas o arquivo da proposta não foi gravado: `
        + `${mensagemDeErro(erro, 'falha no envio.')} Tente de novo editando o projeto.`,
      );
    } finally {
      setProgressoProposta(null);
      setSalvando(false);
    }

    fecharForm();
    await carregar();
  }

  async function confirmarAlternarStatus() {
    if (!projetoParaAlternar) return;

    setSalvando(true);
    try {
      if (projetoParaAlternar.ativo) {
        await projetosService.inativar(projetoParaAlternar.id);
        mostrarSucesso('Projeto inativado.');
      } else {
        await projetosService.ativar(projetoParaAlternar.id);
        mostrarSucesso('Projeto ativado.');
      }
      setProjetoParaAlternar(null);
      await carregar();
    } catch {
      mostrarErro('Não foi possível alterar o status do projeto.');
    } finally {
      setSalvando(false);
    }
  }

  if (mostrarForm) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">{projetoEmEdicao ? 'Editar Projeto' : 'Novo Projeto'}</h2>
        <ProjetoForm
          contas={contas}
          gerentes={gerentes}
          tipos={tipos}
          projeto={projetoEmEdicao ?? undefined}
          salvando={salvando}
          errosServidor={errosServidor}
          progressoProposta={progressoProposta}
          onSubmit={salvar}
          onCancelar={fecharForm}
        />
      </div>
    );
  }

  return (
    <>
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        {!ehAdministrador && (
          <p className="text-muted small mb-3">Projetos em que você é o gerente responsável. Abra um projeto para gerenciar a equipe.</p>
        )}
        <FiltroToolbar
          busca={busca}
          onBuscaChange={setBusca}
          status={status}
          onStatusChange={setStatus}
          onNovo={ehAdministrador && !abrindoForm ? () => abrirForm(null) : undefined}
          novoLabel="Novo Projeto"
          buscaPlaceholder="Buscar por nome ou código..."
        />
        {carregando
          ? <Spinner bloco rotulo="Carregando projetos..." />
          : <ProjetosList
              projetos={projetos}
              podeEditarCadastro={ehAdministrador}
              onEditar={(projeto) => { if (!abrindoForm) abrirForm(projeto); }}
              onAlternarStatus={setProjetoParaAlternar}
            />}
      </div>

      <ConfirmDialog
        aberto={projetoParaAlternar !== null}
        titulo={projetoParaAlternar?.ativo ? 'Inativar projeto' : 'Ativar projeto'}
        mensagem={projetoParaAlternar?.ativo
          ? `O projeto "${projetoParaAlternar?.nome}" deixará de aceitar novos apontamentos. Deseja continuar?`
          : `O projeto "${projetoParaAlternar?.nome}" voltará a aceitar apontamentos. Deseja continuar?`}
        textoConfirmar={projetoParaAlternar?.ativo ? 'Inativar' : 'Ativar'}
        perigoso={projetoParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setProjetoParaAlternar(null)}
      />
    </>
  );
}
