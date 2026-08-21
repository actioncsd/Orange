import { FiEdit2 } from 'react-icons/fi';
import type { Usuario } from '../../../../shared/services/usuariosService';

interface UsuariosListProps {
  usuarios: Usuario[];
  onEditar: (usuario: Usuario) => void;
  onAtivar: (usuario: Usuario) => void;
  onInativar: (usuario: Usuario) => void;
}

export function UsuariosList({ usuarios, onEditar, onAtivar, onInativar }: UsuariosListProps) {
  if (usuarios.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum usuário encontrado.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Nome</th>
            <th>Email</th>
            <th>Perfil</th>
            <th>Status</th>
            <th className="text-end">Editar</th>
          </tr>
        </thead>
        <tbody>
          {usuarios.map((usuario) => (
            <tr key={usuario.id}>
              <td>{usuario.nome}</td>
              <td>{usuario.email}</td>
              <td><span className="badge text-bg-primary">{usuario.perfil}</span></td>
              <td>
                <div className="form-check form-switch mb-0">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    checked={usuario.ativo}
                    onChange={() => (usuario.ativo ? onInativar(usuario) : onAtivar(usuario))}
                    aria-label={usuario.ativo ? `Inativar ${usuario.nome}` : `Ativar ${usuario.nome}`}
                  />
                  <label className="form-check-label small">{usuario.ativo ? 'Ativo' : 'Inativo'}</label>
                </div>
              </td>
              <td className="text-end">
                <button className="btn btn-sm btn-outline-secondary" onClick={() => onEditar(usuario)} aria-label={`Editar ${usuario.nome}`}>
                  <FiEdit2 aria-hidden="true" />
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
