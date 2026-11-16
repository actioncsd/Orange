import { Navigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { Landing } from '../../pages/Landing/Landing';
import { paginaInicial } from './paginaInicial';

/** Endereço raiz: o visitante vê a landing; quem já está logado vai direto para a sua página inicial. */
export function RaizPublica() {
  const { usuario, isAuthenticated, ehAdminPlataforma } = useAuth();

  // A landing aparece de imediato, sem esperar a consulta da sessão (RN-A2/A4).
  // Se a consulta terminar e houver sessão, o logado é levado à página inicial.
  if (isAuthenticated && usuario) {
    return <Navigate to={paginaInicial(usuario, ehAdminPlataforma)} replace />;
  }

  return <Landing />;
}