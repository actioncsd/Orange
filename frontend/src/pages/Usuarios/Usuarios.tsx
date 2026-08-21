import { useCallback, useEffect, useState } from 'react';
import { UsuarioForm } from './components/UsuarioForm/UsuarioForm';
import type { UsuarioFormValues } from './components/UsuarioForm/UsuarioForm';
import { UsuariosList } from './components/UsuariosList/UsuariosList';
import { usuariosService } from '../../shared/services/usuariosService';
import type { Usuario } from '../../shared/services/usuariosService';
import { parceirosService } from '../../shared/services/parceirosService';
import type { Parceiro } from '../../shared/types/Parceiro';
import { FiltroToolbar } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';

export function Usuarios() {
  const { mostrarSucesso, mostrarErro } = useToast();
  const [usuarios, setUsuarios] = useState<Usuario[]>([]);
  const [parceiros, setParceiros] = useState<Parceiro[]>([]);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const buscaDebounced = useDebouncedValue(busca);

  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [mostrarForm, setMostrarForm] = useState(false);
  const [usuarioEmEdicao, setUsuarioEmEdicao] = useState<Usuario | null>(null);
  const [usuarioParaAlternar, setUsuarioParaAlternar] = useState<Usuario | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setUsuarios(await usuariosService.search({ busca: buscaDebounced || undefined, ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar os usuários.');
    } finally {
      setCarregando(false);
    }
  }, [buscaDebounced, status, mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  useEffect(() => {
    parceirosService.search({ ativo: true }).then(setParceiros).catch(() => setParceiros([]));
  }, []);

  function abrirNovo() {
    setUsuarioEmEdicao(null);
    setMostrarForm(true);
  }

  function abrirEdicao(usuario: Usuario) {
    setUsuarioEmEdicao(usuario);
    setMostrarForm(true);
  }

  function fecharForm() {
    setMostrarForm(false);
    setUsuarioEmEdicao(null);
  }

  async function salvar(values: UsuarioFormValues) {
    setSalvando(true);
    try {
      if (usuarioEmEdicao) {
        await usuariosService.update(usuarioEmEdicao.id, { parceiroId: values.parceiroId, nome: values.nome, perfil: values.perfil });
        mostrarSucesso('Usuário atualizado com sucesso.');
      } else {
        await usuariosService.create(values);
        mostrarSucesso('Usuário criado com sucesso.');
      }
      fecharForm();
      await carregar();
    } catch {
      mostrarErro('Não foi possível salvar o usuário. Verifique se o email já está em uso.');
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAlternarStatus() {
    if (!usuarioParaAlternar) return;

    setSalvando(true);
    try {
      if (usuarioParaAlternar.ativo) {
        await usuariosService.inativar(usuarioParaAlternar.id);
        mostrarSucesso('Usuário inativado.');
      } else {
        await usuariosService.ativar(usuarioParaAlternar.id);
        mostrarSucesso('Usuário ativado.');
      }
      setUsuarioParaAlternar(null);
      await carregar();
    } catch {
      mostrarErro('Não foi possível alterar o status do usuário.');
    } finally {
      setSalvando(false);
    }
  }

  if (mostrarForm) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">{usuarioEmEdicao ? 'Editar Usuário' : 'Novo Usuário'}</h2>
        <UsuarioForm
          parceiros={parceiros}
          valoresIniciais={usuarioEmEdicao ?? undefined}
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
        <FiltroToolbar
          busca={busca}
          onBuscaChange={setBusca}
          status={status}
          onStatusChange={setStatus}
          onNovo={abrirNovo}
          novoLabel="Novo Usuário"
          buscaPlaceholder="Buscar por nome..."
        />
        {carregando
          ? <Spinner bloco rotulo="Carregando usuários..." />
          : <UsuariosList
              usuarios={usuarios}
              onEditar={abrirEdicao}
              onAtivar={setUsuarioParaAlternar}
              onInativar={setUsuarioParaAlternar}
            />}
      </div>

      <ConfirmDialog
        aberto={usuarioParaAlternar !== null}
        titulo={usuarioParaAlternar?.ativo ? 'Inativar usuário' : 'Ativar usuário'}
        mensagem={usuarioParaAlternar?.ativo
          ? `O usuário "${usuarioParaAlternar?.nome}" perderá o acesso ao sistema. Deseja continuar?`
          : `O usuário "${usuarioParaAlternar?.nome}" voltará a ter acesso ao sistema. Deseja continuar?`}
        textoConfirmar={usuarioParaAlternar?.ativo ? 'Inativar' : 'Ativar'}
        perigoso={usuarioParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setUsuarioParaAlternar(null)}
      />
    </>
  );
}
