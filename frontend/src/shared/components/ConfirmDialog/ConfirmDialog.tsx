import { useEffect } from 'react';
import { FiAlertTriangle } from 'react-icons/fi';
import { Button } from '../Button/Button';

interface ConfirmDialogProps {
  aberto: boolean;
  titulo: string;
  mensagem: string;
  textoConfirmar?: string;
  textoCancelar?: string;
  perigoso?: boolean;
  carregando?: boolean;
  onConfirmar: () => void;
  onCancelar: () => void;
}

export function ConfirmDialog({
  aberto, titulo, mensagem,
  textoConfirmar = 'Confirmar', textoCancelar = 'Cancelar',
  perigoso = false, carregando = false, onConfirmar, onCancelar,
}: ConfirmDialogProps) {
  useEffect(() => {
    if (!aberto) return;

    function aoPressionarTecla(evento: KeyboardEvent) {
      if (evento.key === 'Escape') onCancelar();
    }

    document.addEventListener('keydown', aoPressionarTecla);
    return () => document.removeEventListener('keydown', aoPressionarTecla);
  }, [aberto, onCancelar]);

  if (!aberto) return null;

  return (
    <>
      <div className="modal-backdrop fade show" onClick={onCancelar} />
      <div className="modal fade show d-block" role="dialog" aria-modal="true" aria-labelledby="confirm-dialog-titulo">
        <div className="modal-dialog modal-dialog-centered">
          <div className="modal-content border-0 shadow">
            <div className="modal-header border-0 pb-0">
              <h5 className="modal-title d-flex align-items-center gap-2" id="confirm-dialog-titulo">
                {perigoso && <FiAlertTriangle className="text-danger" aria-hidden="true" />}
                {titulo}
              </h5>
              <button type="button" className="btn-close" aria-label="Fechar" onClick={onCancelar} />
            </div>
            <div className="modal-body">
              <p className="mb-0 text-muted">{mensagem}</p>
            </div>
            <div className="modal-footer border-0 pt-0">
              <Button variant="ghost" onClick={onCancelar} disabled={carregando}>
                {textoCancelar}
              </Button>
              <button
                type="button"
                className={`btn ${perigoso ? 'btn-danger' : 'btn-primary'}`}
                onClick={onConfirmar}
                disabled={carregando}
              >
                {carregando ? 'Processando...' : textoConfirmar}
              </button>
            </div>
          </div>
        </div>
      </div>
    </>
  );
}
