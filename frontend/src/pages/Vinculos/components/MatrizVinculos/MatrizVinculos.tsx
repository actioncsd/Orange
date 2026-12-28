import { Link } from 'react-router-dom';
import type { MatrizDeVinculos, Vinculo, VisaoDosVinculos } from '../../../../shared/types/Vinculo';
import { ROTULO_FUNCAO_PARCEIRO } from '../../../../shared/types/Parceiro';
import { formatarHoras } from '../../../../shared/utils/formatters';
import styles from './MatrizVinculos.module.css';

interface MatrizVinculosProps {
  matriz: MatrizDeVinculos;
  visao: VisaoDosVinculos;
}

/** Uma linha ou coluna da matriz, seja colaborador ou projeto. */
interface ItemDoEixo {
  id: string;
  titulo: string;
  detalhe: string;
  /** Página do item, quando existe. */
  link?: string;
}

const chave = (linhaId: string, colunaId: string) => `${linhaId}|${colunaId}`;

function Cabecalho({ item }: { item: ItemDoEixo }) {
  return (
    <>
      <div className="text-truncate" title={item.titulo}>
        {item.link ? <Link to={item.link} className="text-decoration-none">{item.titulo}</Link> : item.titulo}
      </div>
      <div className="small fw-normal text-muted text-truncate" title={item.detalhe}>{item.detalhe}</div>
    </>
  );
}

function Horas({ vinculo }: { vinculo: Vinculo }) {
  return (
    <span className={`${styles.horas} ${vinculo.ativo ? '' : styles.inativo}`}>
      {formatarHoras(vinculo.horasPlanejadas)}
      {!vinculo.ativo && <span className="d-block small">inativo</span>}
    </span>
  );
}

/** Colaboradores x projetos com as horas planejadas de cada vínculo. No celular, vira uma lista que abre por linha. */
export function MatrizVinculos({ matriz, visao }: MatrizVinculosProps) {
  const porColaborador = visao === 'PorColaborador';

  const colaboradores: ItemDoEixo[] = matriz.colaboradores.map((colaborador) => ({
    id: colaborador.id, titulo: colaborador.nome, detalhe: ROTULO_FUNCAO_PARCEIRO[colaborador.funcao],
  }));
  const projetos: ItemDoEixo[] = matriz.projetos.map((projeto) => ({
    id: projeto.id, titulo: projeto.codigoProjeto, detalhe: projeto.nome, link: `/projetos/${projeto.id}`,
  }));

  const linhas = porColaborador ? colaboradores : projetos;
  const colunas = porColaborador ? projetos : colaboradores;
  const vinculos = new Map(matriz.vinculos.map((vinculo) => [
    porColaborador ? chave(vinculo.parceiroId, vinculo.projetoId) : chave(vinculo.projetoId, vinculo.parceiroId),
    vinculo,
  ]));

  return (
    <>
      <div className={`${styles.rolagem} d-none d-md-block`} role="region" aria-label="Matriz de vínculos" tabIndex={0}>
        <table className={`table align-middle mb-0 ${styles.tabela}`}>
          <thead>
            <tr>
              <th scope="col">{porColaborador ? 'Colaborador' : 'Projeto'}</th>
              {colunas.map((coluna) => <th key={coluna.id} scope="col" className="text-center"><Cabecalho item={coluna} /></th>)}
            </tr>
          </thead>
          <tbody>
            {linhas.map((linha) => (
              <tr key={linha.id}>
                <th scope="row"><Cabecalho item={linha} /></th>
                {colunas.map((coluna) => {
                  const vinculo = vinculos.get(chave(linha.id, coluna.id));
                  return <td key={coluna.id} className="text-center">{vinculo && <Horas vinculo={vinculo} />}</td>;
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <ul className="list-unstyled d-md-none d-flex flex-column gap-2 mb-0" aria-label={porColaborador ? 'Vínculos por colaborador' : 'Vínculos por projeto'}>
        {linhas.map((linha) => {
          const vinculadas = colunas.filter((coluna) => vinculos.has(chave(linha.id, coluna.id)));
          return (
            <li key={linha.id}>
              <details className={styles.item}>
                <summary>
                  <span className="fw-semibold">{linha.titulo}</span>
                  <span className="small text-muted"> · {linha.detalhe} · {vinculadas.length} {vinculadas.length === 1 ? 'vínculo' : 'vínculos'}</span>
                </summary>
                {vinculadas.length === 0 ? (
                  <p className="small text-muted px-3 mb-3">Nenhum vínculo.</p>
                ) : (
                  <ul className="list-unstyled px-3 mb-3 d-flex flex-column gap-2">
                    {vinculadas.map((coluna) => (
                      <li key={coluna.id} className="d-flex align-items-center justify-content-between gap-2">
                        <div className="min-w-0"><Cabecalho item={coluna} /></div>
                        <span className="text-center flex-shrink-0"><Horas vinculo={vinculos.get(chave(linha.id, coluna.id))!} /></span>
                      </li>
                    ))}
                  </ul>
                )}
              </details>
            </li>
          );
        })}
      </ul>
    </>
  );
}
