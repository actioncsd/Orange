import { useCallback, useEffect, useState } from 'react';
import { ApontamentoForm } from './components/ApontamentoForm/ApontamentoForm';
import type { ApontamentoFormValues } from './components/ApontamentoForm/ApontamentoForm';
import { ApontamentosList } from './components/ApontamentosList/ApontamentosList';
import { ResumoHorasDia } from './components/ResumoHorasDia/ResumoHorasDia';
import { parceirosService } from '../../shared/services/parceirosService';
import { apontamentosService } from '../../shared/services/apontamentosService';
import type { Parceiro } from '../../shared/types/Parceiro';
import type { Projeto } from '../../shared/types/Projeto';
import type { ApontamentoProjeto, ResumoHorasDia as ResumoHorasDiaType } from '../../shared/types/Apontamento';
import { hoje } from '../../shared/utils/date';
import { useAuth } from '../../shared/context/AuthContext';
import { useToast } from '../../shared/context/ToastContext';
import { Spinner } from '../../shared/components/Spinner/Spinner';

export function Apontamentos() {
  const { usuario } = useAuth();
  const { mostrarSucesso, mostrarErro } = useToast();
  // Gestor e Colaborador formam o universo "Parceiro": só apontam/consultam em nome próprio.
  const ehParceiro = usuario?.perfil === 'Gestor' || usuario?.perfil === 'Colaborador';
  const parceiroFixo = ehParceiro ? (usuario?.parceiroId ?? undefined) : undefined;

  const [parceiros, setParceiros] = useState<Parceiro[]>([]);
  const [projetosVinculados, setProjetosVinculados] = useState<Projeto[]>([]);
  const [apontamentos, setApontamentos] = useState<ApontamentoProjeto[]>([]);
  const [resumo, setResumo] = useState<ResumoHorasDiaType | null>(null);
  const [resumoPreview, setResumoPreview] = useState<ResumoHorasDiaType | null>(null);
  const [parceiroSelecionado, setParceiroSelecionado] = useState(parceiroFixo ?? '');
  const [salvando, setSalvando] = useState(false);
  const [carregandoDia, setCarregandoDia] = useState(false);

  useEffect(() => {
    if (!ehParceiro) {
      parceirosService.search({ ativo: true }).then(setParceiros).catch(() => setParceiros([]));
    }
  }, [ehParceiro]);

  // Só mostra projetos aos quais o parceiro escolhido tem vínculo ativo — evita que o usuário
  // tente apontar horas numa combinação inválida e só descubra o erro depois do submit.
  const carregarProjetosVinculados = useCallback((parceiroId: string) => {
    if (!parceiroId) {
      setProjetosVinculados([]);
      return;
    }
    parceirosService.listProjetosVinculados(parceiroId).then(setProjetosVinculados).catch(() => setProjetosVinculados([]));
  }, []);

  useEffect(() => {
    if (parceiroFixo) carregarProjetosVinculados(parceiroFixo);
  }, [parceiroFixo, carregarProjetosVinculados]);

  const carregarResumoPreview = useCallback((parceiroId: string, data: string) => {
    if (!parceiroId || !data) {
      setResumoPreview(null);
      return;
    }
    apontamentosService.resumoDia(parceiroId, data).then(setResumoPreview).catch(() => setResumoPreview(null));
  }, []);

  const carregarDia = useCallback(async (parceiroId: string) => {
    setCarregandoDia(true);
    try {
      const data = hoje();
      const [apontamentosDoDia, resumoDoDia] = await Promise.all([
        apontamentosService.listByParceiroEData(parceiroId, data, data),
        apontamentosService.resumoDia(parceiroId, data),
      ]);
      setApontamentos(apontamentosDoDia);
      setResumo(resumoDoDia);
    } catch {
      mostrarErro('Não foi possível carregar os apontamentos do dia.');
    } finally {
      setCarregandoDia(false);
    }
  }, [mostrarErro]);

  useEffect(() => {
    if (parceiroFixo) carregarDia(parceiroFixo);
  }, [parceiroFixo, carregarDia]);

  async function handleSubmit(values: ApontamentoFormValues) {
    setSalvando(true);
    try {
      await apontamentosService.create(values);
      mostrarSucesso('Apontamento registrado com sucesso.');
      setParceiroSelecionado(values.parceiroId);
      await carregarDia(values.parceiroId);
    } catch {
      mostrarErro('Não foi possível registrar o apontamento. Verifique se o parceiro tem vínculo ativo com o projeto.');
    } finally {
      setSalvando(false);
    }
  }

  return (
    <div className="d-flex flex-column gap-4">
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">Novo Apontamento</h2>
        <ApontamentoForm
          parceiros={parceiros}
          projetos={projetosVinculados}
          parceiroFixo={parceiroFixo}
          resumoPreview={resumoPreview}
          salvando={salvando}
          onSubmit={handleSubmit}
          onParceiroOuDataChange={(parceiroId, data) => {
            carregarProjetosVinculados(parceiroId);
            carregarResumoPreview(parceiroId, data);
          }}
        />
      </div>

      {parceiroSelecionado && (
        <div className="card p-3 p-md-4 border-0 shadow-sm">
          <h2 className="h5 mb-3">Hoje</h2>
          {carregandoDia ? (
            <Spinner bloco rotulo="Carregando apontamentos..." />
          ) : (
            <>
              <ResumoHorasDia resumo={resumo} />
              <ApontamentosList apontamentos={apontamentos} projetos={projetosVinculados} />
            </>
          )}
        </div>
      )}
    </div>
  );
}
