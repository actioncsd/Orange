import { Link } from 'react-router-dom';
import type { IconType } from 'react-icons';
import { FiClock, FiDollarSign, FiUsers } from 'react-icons/fi';
import styles from './Landing.module.css';

interface Destaque {
  titulo: string;
  texto: string;
  Icon: IconType;
}

const DESTAQUES: Destaque[] = [
  {
    titulo: 'Apontamento de horas',
    texto: 'Os consultores registram as horas trabalhadas em cada projeto, de qualquer dispositivo.',
    Icon: FiClock,
  },
  {
    titulo: 'Custo e margem',
    texto: 'Acompanhe o custo de cada projeto já considerando o imposto da organização.',
    Icon: FiDollarSign,
  },
  {
    titulo: 'Equipe, projeto e conta',
    texto: 'Veja as horas e os custos por equipe, por projeto e por conta ou cliente.',
    Icon: FiUsers,
  },
];

const PASSOS = [
  'Crie sua conta e sua organização',
  'Cadastre projetos e convide a equipe',
  'Acompanhe horas e custos',
];

const PERFIS = [
  { nome: 'Administrador', descricao: 'Configura a organização, as contas e os projetos e gerencia a equipe.' },
  { nome: 'Gestor', descricao: 'Acompanha os projetos pelos quais responde e convida colaboradores para eles.' },
  { nome: 'Colaborador', descricao: 'Registra as próprias horas e acompanha os projetos em que está alocado.' },
];

export function Landing() {
  return (
    <div className="d-flex flex-column" style={{ minHeight: '100svh' }}>
      <header className={`${styles.cabecalho} py-2`}>
        <div className="container d-flex align-items-center justify-content-between gap-2">
          <div className="d-flex align-items-center gap-2">
            <span
              className={`${styles.logoMark} d-inline-flex align-items-center justify-content-center rounded-3 fw-bold flex-shrink-0`}
              aria-hidden="true"
            >
              AO
            </span>
            <span className={`${styles.marca} fw-semibold`}>Action Orange</span>
          </div>
          <nav className="d-flex align-items-center gap-2" aria-label="Acesso">
            <Link to="/login" className="btn btn-outline-secondary">Entrar</Link>
            <Link to="/registrar" className="btn btn-primary">Criar conta</Link>
          </nav>
        </div>
      </header>

      <main className="flex-grow-1">
        <section className="container py-5" aria-labelledby="landing-titulo">
          <div className="row align-items-center g-4 g-lg-5">
            <div className="col-12 col-lg-6">
              <h1 id="landing-titulo" className="display-6 fw-semibold mb-3">
                Controle de horas e custo dos seus projetos, em um só lugar
              </h1>
              <p className="lead text-muted mb-4">Apontamento, equipe e margem por projeto, sem planilhas.</p>
              <div className="d-flex flex-wrap align-items-center gap-3">
                <Link to="/registrar" className="btn btn-primary btn-lg">Criar conta</Link>
                <span className="text-muted">
                  Já tem conta? <Link to="/login">Entrar</Link>
                </span>
              </div>
            </div>
            <div className="col-12 col-lg-6">
              <img
                src="/landing/dashboard.webp"
                alt="Tela de Dashboard do Action Orange com horas e custo por projeto"
                width={1280}
                height={720}
                decoding="async"
                className={`${styles.heroImagem} rounded-3`}
              />
            </div>
          </div>
        </section>

        <section className="container py-5" aria-labelledby="landing-cuida">
          <h2 id="landing-cuida" className="h4 mb-4">Do que o sistema cuida</h2>
          <div className="row row-cols-1 row-cols-md-3 g-3">
            {DESTAQUES.map(({ titulo, texto, Icon }) => (
              <div className="col" key={titulo}>
                <div className="card border-0 shadow-sm h-100">
                  <div className="card-body">
                    <span className={`${styles.icone} d-inline-flex align-items-center justify-content-center rounded-3 text-bg-primary mb-3`}>
                      <Icon size={20} aria-hidden="true" />
                    </span>
                    <h3 className="h6">{titulo}</h3>
                    <p className="text-muted mb-0">{texto}</p>
                  </div>
                </div>
              </div>
            ))}
          </div>
        </section>

        <section className="container py-5" aria-labelledby="landing-como-funciona">
          <h2 id="landing-como-funciona" className="h4 mb-4">Como funciona</h2>
          <ol className="row row-cols-1 row-cols-md-3 g-3 list-unstyled mb-0">
            {PASSOS.map((passo, indice) => (
              <li className="col" key={passo}>
                <div className="card border-0 shadow-sm h-100">
                  <div className="card-body d-flex align-items-center gap-3">
                    <span className={`${styles.numero} d-inline-flex align-items-center justify-content-center rounded-circle text-bg-primary fw-semibold flex-shrink-0`}>
                      {indice + 1}
                    </span>
                    <span className="fw-semibold">{passo}</span>
                  </div>
                </div>
              </li>
            ))}
          </ol>
        </section>

        <section className="container py-5" aria-labelledby="landing-perfis">
          <h2 id="landing-perfis" className="h4 mb-4">Para cada perfil</h2>
          <div className="row row-cols-1 row-cols-md-3 g-3">
            {PERFIS.map(({ nome, descricao }) => (
              <div className="col" key={nome}>
                <div className="card border-0 shadow-sm h-100">
                  <div className="card-body">
                    <h3 className="h6">{nome}</h3>
                    <p className="text-muted mb-0">{descricao}</p>
                  </div>
                </div>
              </div>
            ))}
          </div>
        </section>

        <section className="container py-5 text-center" aria-labelledby="landing-chamada-final">
          <h2 id="landing-chamada-final" className="h3 mb-3">Comece em menos de 1 minuto</h2>
          <Link to="/registrar" className="btn btn-primary btn-lg">Criar conta</Link>
        </section>
      </main>

      <footer className="border-top py-3">
        <div className="container d-flex flex-wrap align-items-center justify-content-between gap-2 text-muted small">
          <span>Action Orange · {new Date().getFullYear()}</span>
          <Link to="/login">Entrar</Link>
        </div>
      </footer>
    </div>
  );
}