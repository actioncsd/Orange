import { Button } from '../Button/Button';

interface PaginacaoProps {
  pagina: number;
  tamanho: number;
  total: number;
  /** O que está sendo paginado, ex.: "colaboradores". */
  rotulo: string;
  onMudar: (pagina: number) => void;
}

/** Não aparece quando tudo cabe em uma página. */
export function Paginacao({ pagina, tamanho, total, rotulo, onMudar }: PaginacaoProps) {
  const totalDePaginas = Math.ceil(total / tamanho);
  if (totalDePaginas <= 1) return null;

  const primeiro = (pagina - 1) * tamanho + 1;
  const ultimo = Math.min(pagina * tamanho, total);

  return (
    <nav className="d-flex flex-wrap align-items-center justify-content-between gap-2 mt-3" aria-label={`Paginação de ${rotulo}`}>
      <span className="small text-muted" aria-live="polite">{primeiro} a {ultimo} de {total} {rotulo}</span>
      <div className="d-flex gap-2">
        <Button type="button" variant="ghost" className="btn-sm" disabled={pagina <= 1} onClick={() => onMudar(pagina - 1)}>Anterior</Button>
        <Button type="button" variant="ghost" className="btn-sm" disabled={pagina >= totalDePaginas} onClick={() => onMudar(pagina + 1)}>Próxima</Button>
      </div>
    </nav>
  );
}
