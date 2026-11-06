import { Navigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { Spinner } from '../components/Spinner/Spinner';
import { Landing } from '../../pages/Landing/Landing';
import { paginaInicial } from './paginaInicial';

/** Endereço raiz: o visitante vê a landing; quem já está logado vai direto para a sua página inicial. */
export function RaizPublica() {
  const { usuario, isAuthenticated, carregando, ehAdminPlataforma } = useAuth();

  // Enquanto a sessão do cookie é consultada, não dá para saber se é visitante: não mostra a landing para quem está logado.
  if (carregando) {
    return <Spinner bloco rotulo="Carregando sessão..." />;
  }

  if (isAuthenticated && usuario) {
    return <Navigate to={paginaInicial(usuario, ehAdminPlataforma)} replace />;
  }

  return <Landing />;
}