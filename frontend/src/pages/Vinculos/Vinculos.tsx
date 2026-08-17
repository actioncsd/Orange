import { useCallback, useEffect, useState } from 'react';
import axios from 'axios';
import { VinculoForm } from './components/VinculoForm/VinculoForm';
import { VinculosList } from './components/VinculosList/VinculosList';
import { projetosService } from '../../shared/services/projetosService';
import type { AtualizarPlanejamentoInput, CriarPlanejamentoInput } from '../../shared/services/projetosService';
import { parceirosService } from '../../shared/services/parceirosService';
import type { Projeto } from '../../shared/types/Projeto';
import type { Parceiro } from '../../shared/types/Parceiro';
import type { PlanejamentoProjeto } from '../../shared/types/PlanejamentoProjeto';
import { Button } from '../../shared/components/Button/Button';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { useToast } from '../../shared/context/ToastContext';
import { FiPlus } from 'react-icons/fi';

export function Vinculos() {
  const { mostrarSucesso, mostrarErro } = useToast();
  const [projetos, setProjetos] = useState<Projeto[]>([]);
  const [parceiros, setParceiros] = useState<Parceiro[]>([]);
  const [projetoId, setProjetoId] = useState('');
  const [buscaProjeto, setBuscaProjeto] = useState('');
  const [vinculos, setVinculos] = useState<PlanejamentoProjeto[]>([]);

  const [carregando, setCarregando] = useState(false);
  const [salvando, setSalvando] = useState(false);
  const [mostrarForm, setMostrarForm] = useState(false);
  const [vinculoEmEdicao, setVinculoEmEdicao] = useState<PlanejamentoProjeto | null>(null);
  const [vinculoParaAlternar, setVinculoParaAlternar] = useState<PlanejamentoProjeto | null>(null);

  function extrairMensagemErro(erro: unknown, mensagemPadrao: string): string {
    if (axios.isAxiosError(erro) && typeof erro.response?.data?.error === 'string') {
      return erro.response.data.error;
    }
    return mensagemPadrao;
  }

  useEffect(() => {
    projetosService.search({}).then(setProjetos).catch(() => setProjetos([]));
    parceirosService.search({}).then(setParceiros).catch(() => setParceiros([]));
  }, []);

  const carregarVinculos = useCallback(async () => {
    if (!projetoId) {
      setVinculos([]);
      return;
    }

    setCarregando(true);
    try {
      setVinculos(await projetosService.listPlanejamentos(projetoId));
    } catch {
      mostrarErro('Não foi possível carregar os vínculos do projeto.');
    } finally {
      setCarregando(false);
    }
  }, [projetoId, mostrarErro]);

  useEffect(() => {
    carregarVinculos();
  }, [carregarVinculos]);

  function abrirNovo() {
    setVinculoEmEdicao(null);
    setMostrarForm(true);
  }

  function abrirEdicao(vinculo: PlanejamentoProjeto) {
    setVinculoEmEdicao(vinculo);
    setMostrarForm(true);
  }

  function fecharForm() {
    setMostrarForm(false);
    setVinculoEmEdicao(null);
  }

  async function salvar(values: CriarPlanejamentoInput | AtualizarPlanejamentoInput) {
    setSalvando(true);
    try {
      if (vinculoEmEdicao) {
        await projetosService.atualizarPlanejamento(vinculoEmEdicao.id, values as AtualizarPlanejamentoInput);
        mostrarSucesso('Vínculo atualizado com sucesso.');
      } else {
        await projetosService.criarPlanejamento(projetoId, values as CriarPlanejamentoInput);
        mostrarSucesso('Vínculo criado com sucesso.');
      }
      fecharForm();
      await carregarVinculos();
    } catch (erro) {
      mostrarErro(extrairMensagemErro(erro, 'Não foi possível salvar o vínculo.'));
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAlternarStatus() {
    if (!vinculoParaAlternar) return;

    setSalvando(true);
    try {
      if (vinculoParaAlternar.ativo) {
        await projetosService.inativarPlanejamento(vinculoParaAlternar.id);
        mostrarSucesso('Vínculo inativado.');
      } else {
        await projetosService.ativarPlanejamento(vinculoParaAlternar.id);
        mostrarSucesso('Vínculo ativado.');
      }
      setVinculoParaAlternar(null);
      await carregarVinculos();
    } catch (erro) {
      mostrarErro(extrairMensagemErro(erro, 'Não foi possível alterar o status do vínculo.'));
    } finally {
      setSalvando(false);
    }
  }

  return (
    <>
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <div className="d-flex flex-wrap gap-2 mb-3">
          <div style={{ minWidth: 220 }}>
            <label className="form-label" htmlFor="vinculos-busca-projeto">Buscar projeto</label>
            <input
              id="vinculos-busca-projeto"
              className="form-control"
              aria-label="Buscar projeto por nome ou código"
              placeholder="Digite para filtrar..."
              value={buscaProjeto}
              onChange={(e) => setBuscaProjeto(e.target.value)}
            />
          </div>

          <div style={{ minWidth: 300 }}>
            <label className="form-label" htmlFor="vinculos-projeto">Projeto</label>
            <select
              id="vinculos-projeto"
              className="form-select"
              aria-label="Projeto"
              value={projetoId}
              onChange={(e) => setProjetoId(e.target.value)}
            >
              <option value="">Selecione um projeto...</option>
              {projetos
                .filter((projeto) => {
                  const termo = buscaProjeto.trim().toLowerCase();
                  if (!termo) return true;
                  return projeto.nome.toLowerCase().includes(termo) || projeto.codigoProjeto.toLowerCase().includes(termo);
                })
                .map((projeto) => (
                  <option key={projeto.id} value={projeto.id}>
                    {projeto.codigoProjeto} — {projeto.nome}
                  </option>
                ))}
            </select>
          </div>
        </div>

        {!projetoId && <p className="text-muted mb-0">Selecione um projeto para ver e gerenciar seus vínculos.</p>}

        {projetoId && mostrarForm && (
          <>
            <h2 className="h5 mb-3">{vinculoEmEdicao ? 'Editar Vínculo' : 'Novo Vínculo'}</h2>
            <VinculoForm
              parceiros={parceiros}
              valoresIniciais={vinculoEmEdicao ?? undefined}
              salvando={salvando}
              onSubmit={salvar}
              onCancelar={fecharForm}
            />
          </>
        )}

        {projetoId && !mostrarForm && (
          <>
            <div className="d-flex justify-content-end mb-3">
              <Button type="button" onClick={abrirNovo} className="d-flex align-items-center gap-2">
                <FiPlus aria-hidden="true" /> Novo Vínculo
              </Button>
            </div>
            {carregando
              ? <Spinner bloco rotulo="Carregando vínculos..." />
              : <VinculosList
                  vinculos={vinculos}
                  parceiros={parceiros}
                  onEditar={abrirEdicao}
                  onAtivar={setVinculoParaAlternar}
                  onInativar={setVinculoParaAlternar}
                />}
          </>
        )}
      </div>

      <ConfirmDialog
        aberto={vinculoParaAlternar !== null}
        titulo={vinculoParaAlternar?.ativo ? 'Inativar vínculo' : 'Ativar vínculo'}
        mensagem={vinculoParaAlternar?.ativo
          ? 'O parceiro perderá acesso para apontar horas neste projeto. Deseja continuar?'
          : 'O parceiro poderá voltar a apontar horas neste projeto. Deseja continuar?'}
        textoConfirmar={vinculoParaAlternar?.ativo ? 'Inativar' : 'Ativar'}
        perigoso={vinculoParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setVinculoParaAlternar(null)}
      />
    </>
  );
}
