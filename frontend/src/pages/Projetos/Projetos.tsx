import { useCallback, useEffect, useState } from 'react';
import { ProjetoForm } from './components/ProjetoForm/ProjetoForm';
import { ProjetosList } from './components/ProjetosList/ProjetosList';
import { projetosService } from '../../shared/services/projetosService';
import type { CreateProjetoInput } from '../../shared/services/projetosService';
import { contasService } from '../../shared/services/contasService';
import { equipeService } from '../../shared/services/equipeService';
import type { Projeto } from '../../shared/types/Projeto';
import type { Conta } from '../../shared/types/Conta';
import type { MembroEquipe } from '../../shared/types/Equipe';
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
  const [projetoEmEdicao, setProjetoEmEdicao] = useState<Projeto | null>(null);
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

  function abrirNovo() {
    setProjetoEmEdicao(null);
    setMostrarForm(true);
  }

  function abrirEdicao(projeto: Projeto) {
    setProjetoEmEdicao(projeto);
    setMostrarForm(true);
  }

  function fecharForm() {
    setMostrarForm(false);
    setProjetoEmEdicao(null);
  }

  async function salvar(values: CreateProjetoInput) {
    setSalvando(true);
    try {
      if (projetoEmEdicao) {
        await projetosService.update(projetoEmEdicao.id, values);
        mostrarSucesso('Projeto atualizado com sucesso.');
      } else {
        await projetosService.create(values);
        mostrarSucesso('Projeto cadastrado com sucesso.');
      }
      fecharForm();
      await carregar();
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível salvar o projeto. Verifique os dados informados.'));
    } finally {
      setSalvando(false);
    }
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
          valoresIniciais={projetoEmEdicao ?? undefined}
          salvando={salvando}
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
          onNovo={ehAdministrador ? abrirNovo : undefined}
          novoLabel="Novo Projeto"
          buscaPlaceholder="Buscar por nome ou código..."
        />
        {carregando
          ? <Spinner bloco rotulo="Carregando projetos..." />
          : <ProjetosList
              projetos={projetos}
              podeEditarCadastro={ehAdministrador}
              onEditar={abrirEdicao}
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
