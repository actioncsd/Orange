import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './shared/context/AuthContext';
import { ThemeProvider } from './shared/context/ThemeContext';
import { ToastProvider } from './shared/context/ToastContext';
import { ProtectedRoute } from './shared/routes/ProtectedRoute';
import { RaizPublica } from './shared/routes/RaizPublica';
import { AppLayout } from './layout/AppLayout/AppLayout';
import { Login } from './pages/Login/Login';
import { Registrar } from './pages/Registrar/Registrar';
import { AceitarConvite } from './pages/AceitarConvite/AceitarConvite';
import { Apontamentos } from './pages/Apontamentos/Apontamentos';
import { MeusProjetos } from './pages/MeusProjetos/MeusProjetos';
import { Dashboard } from './pages/Dashboard/Dashboard';
import { Projetos } from './pages/Projetos/Projetos';
import { ProjetoDetalhe } from './pages/ProjetoDetalhe/ProjetoDetalhe';
import { Equipe } from './pages/Equipe/Equipe';
import { Vinculos } from './pages/Vinculos/Vinculos';
import { Contas } from './pages/Contas/Contas';
import { Organizacao } from './pages/Organizacao/Organizacao';
import { TiposGerente } from './pages/Configuracoes/TiposGerente/TiposGerente';
import { TiposProjeto } from './pages/Configuracoes/TiposProjeto/TiposProjeto';
import { Relatorios } from './pages/Relatorios/Relatorios';
import { NovaOrganizacao } from './pages/NovaOrganizacao/NovaOrganizacao';
import { Plataforma } from './pages/Plataforma/Plataforma';

function App() {
  return (
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          {/* BASE_URL é '/' em dev/produção própria e '/<repo>/' no GitHub Pages. */}
          <BrowserRouter basename={import.meta.env.BASE_URL}>
            <Routes>
              <Route path="/" element={<RaizPublica />} />
              <Route path="/login" element={<Login />} />
              <Route path="/registrar" element={<Registrar />} />
              <Route path="/convite" element={<AceitarConvite />} />
              {/* Links de convites enviados antes da Fase 4 apontam para esta rota. */}
              <Route path="/cadastro-parceiro" element={<AceitarConvite />} />

              <Route element={<ProtectedRoute />}>
                <Route element={<AppLayout />}>
                  <Route path="/organizacoes/nova" element={<NovaOrganizacao />} />

                  {/* Backoffice: não depende de organização ativa. */}
                  <Route element={<ProtectedRoute exigeAdminPlataforma />}>
                    <Route path="/plataforma" element={<Plataforma />} />
                  </Route>

                  <Route element={<ProtectedRoute exigeOrganizacao />}>
                    <Route path="/apontamentos" element={<Apontamentos />} />
                    <Route path="/meus-projetos" element={<MeusProjetos />} />
                    <Route path="/dashboard" element={<Dashboard />} />
                    <Route path="/relatorios" element={<Relatorios />} />
                  </Route>

                  {/* O Gestor gerencia a equipe e vê os vínculos dos projetos em que é o gerente responsável. */}
                  <Route element={<ProtectedRoute perfisPermitidos={['Administrador', 'Gestor']} />}>
                    <Route path="/projetos" element={<Projetos />} />
                    <Route path="/projetos/:id" element={<ProjetoDetalhe />} />
                    <Route path="/equipe/vinculos" element={<Vinculos />} />
                  </Route>

                  <Route element={<ProtectedRoute perfisPermitidos={['Administrador']} />}>
                    <Route path="/equipe" element={<Equipe />} />
                    <Route path="/contas" element={<Contas />} />
                    <Route path="/organizacao" element={<Organizacao />} />
                    <Route path="/configuracoes" element={<Navigate to="/configuracoes/tipos-gerente" replace />} />
                    <Route path="/configuracoes/tipos-gerente" element={<TiposGerente />} />
                    <Route path="/configuracoes/tipos-projeto" element={<TiposProjeto />} />
                    {/* Endereços antigos: Parceiros e Usuários viraram a Equipe da organização. */}
                    <Route path="/parceiros" element={<Navigate to="/equipe" replace />} />
                    <Route path="/usuarios" element={<Navigate to="/equipe" replace />} />
                  </Route>
                </Route>
              </Route>
            </Routes>
          </BrowserRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
}

export default App;
