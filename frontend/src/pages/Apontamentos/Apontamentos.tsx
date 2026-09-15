import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApontamentoForm } from './components/ApontamentoForm/ApontamentoForm';
import type { ApontamentoFormValues } from './components/ApontamentoForm/ApontamentoForm';
import { ApontamentosList } from './components/ApontamentosList/ApontamentosList';
import { ResumoHorasDia } from './components/ResumoHorasDia/ResumoHorasDia';
import { minhaAreaService } from '../../shared/services/minhaAreaService';
import type { MeuApontamento, MeuProjeto, ResumoDiaOrganizacao } from '../../shared/types/MinhaArea';
import { hoje } from '../../shared/utils/date';
import { mensagemDeErro } from '../../shared/utils/erroApi';
import { useToast } from '../../shared/context/ToastContext';
import { Spinner } from '../../shared/components/Spinner/Spinner';

/** Apontamento pessoal: projetos de todas as organizações do usuário, sem escolher parceiro nem trocar de organização. */
export function Apontamentos() {
  const { mostrarSucesso, mostrarErro } = useToast();

  const [projetos, setProjetos] = useState<MeuProjeto[]>([]);
  const [carregandoProjetos, setCarregandoProjetos] = useState(true);
  const [apontamentosDeHoje, setApontamentosDeHoje] = useState<MeuApontamento[]>([]);
  const [resumosDeHoje, setResumosDeHoje] = useState<ResumoDiaOrganizacao[]>([]);
  const [resumosDaData, setResumosDaData] = useState<ResumoDiaOrganizacao[]>([]);
  const [salvando, setSalvando] = useState(false);
  const [carregandoDia, setCarregandoDia] = useState(true);

  const carregarDia = useCallback(async () => {
    setCarregandoDia(true);
    try {
      const data = hoje();
      const [apontamentos, resumos] = await Promise.all([
        minhaAreaService.listarApontamentos(data, data),
        minhaAreaService.resumoDoDia(data),
      ]);
      setApontamentosDeHoje(apontamentos);
      setResumosDeHoje(resumos);
      setResumosDaData(resumos);
    } catch {
      mostrarErro('Não foi possível carregar os apontamentos do dia.');
    } finally {
      setCarregandoDia(false);
    }
  }, [mostrarErro]);

  useEffect(() => {
    minhaAreaService
      .listarProjetos()
      .then(setProjetos)
      .catch(() => mostrarErro('Não foi possível carregar seus projetos.'))
      .finally(() => setCarregandoProjetos(false));
    carregarDia();
  }, [carregarDia, mostrarErro]);

  function carregarResumoDaData(data: string) {
    if (!data) return;
    minhaAreaService.resumoDoDia(data).then(setResumosDaData).catch(() => setResumosDaData([]));
  }

  async function handleSubmit(values: ApontamentoFormValues) {
    setSalvando(true);
    try {
      await minhaAreaService.registrarApontamento(values);
      mostrarSucesso('Apontamento registrado com sucesso.');
      await carregarDia();
      carregarResumoDaData(values.dataApontamento);
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível registrar o apontamento.'));
    } finally {
      setSalvando(false);
    }
  }

  const semProjetoParaApontar = !carregandoProjetos && !projetos.some((projeto) => projeto.podeApontar);

  return (
    <div className="d-flex flex-column gap-4">
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">Novo Apontamento</h2>
        {carregandoProjetos ? (
          <Spinner bloco rotulo="Carregando seus projetos..." />
        ) : semProjetoParaApontar ? (
          <p className="text-muted mb-0">
            Você ainda não está alocado em nenhum projeto em que aponte horas. Quando alguém te convidar para um projeto, ele aparece
            aqui e em <Link to="/meus-projetos">Meus Projetos</Link>.
          </p>
        ) : (
          <ApontamentoForm
            projetos={projetos}
            resumosDaData={resumosDaData}
            salvando={salvando}
            onSubmit={handleSubmit}
            onDataChange={carregarResumoDaData}
          />
        )}
      </div>

      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">Hoje</h2>
        {carregandoDia ? (
          <Spinner bloco rotulo="Carregando apontamentos..." />
        ) : (
          <>
            <div className="mb-2">
              {resumosDeHoje.map((resumo) => (
                <ResumoHorasDia
                  key={resumo.organizacaoId}
                  resumo={resumo}
                  rotulo={resumosDeHoje.length > 1 ? resumo.organizacaoNome : undefined}
                />
              ))}
            </div>
            <ApontamentosList apontamentos={apontamentosDeHoje} />
          </>
        )}
      </div>
    </div>
  );
}
