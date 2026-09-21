import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { Button } from '../../shared/components/Button/Button';
import { PasswordInput } from '../../shared/components/PasswordInput/PasswordInput';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { useAuth } from '../../shared/context/AuthContext';
import { convitesService } from '../../shared/services/convitesService';
import type { ConviteParaAceite } from '../../shared/types/Convite';
import { ROTULO_FUNCAO_PARCEIRO, ROTULO_TIPO_CONTRATO } from '../../shared/types/Parceiro';
import { cpfErrorMessage, maskCpf } from '../../shared/utils/cpf';
import { mensagemDeErro } from '../../shared/utils/erroApi';

/**
 * Página do link do e-mail. Quem ainda não tem conta cria o acesso; quem já tem confirma a senha. Nos dois casos
 * perfil, função, contrato e projeto já vêm definidos por quem convidou.
 */
export function AceitarConvite() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { recarregarSessao } = useAuth();
  const token = searchParams.get('token');

  const [convite, setConvite] = useState<ConviteParaAceite | null>(null);
  const [carregando, setCarregando] = useState(true);
  const [erroConvite, setErroConvite] = useState<string | null>(null);

  const [nome, setNome] = useState('');
  const [cpf, setCpf] = useState('');
  const [senha, setSenha] = useState('');
  const [confirmarSenha, setConfirmarSenha] = useState('');
  const [erro, setErro] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);

  useEffect(() => {
    if (!token) {
      setErroConvite('Link de convite inválido: o token não foi informado.');
      setCarregando(false);
      return;
    }

    convitesService
      .obterParaAceite(token)
      .then(setConvite)
      .catch((e) => setErroConvite(mensagemDeErro(e, 'Não foi possível validar o convite.')))
      .finally(() => setCarregando(false));
  }, [token]);

  function validarNovaConta(): string | null {
    const erroCpf = cpfErrorMessage(cpf);
    if (erroCpf) return `CPF: ${erroCpf}`;
    if (senha.length < 8) return 'A senha deve ter no mínimo 8 caracteres.';
    if (senha !== confirmarSenha) return 'As senhas não coincidem.';
    return null;
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!token || !convite) return;

    const erroValidacao = convite.contaExistente ? null : validarNovaConta();
    if (erroValidacao) {
      setErro(erroValidacao);
      return;
    }

    setEnviando(true);
    setErro(null);
    try {
      if (convite.contaExistente) {
        await convitesService.aceitarComContaExistente(token, senha);
      } else {
        await convitesService.aceitarComNovaConta(token, { nome: nome.trim(), cpf, senha, confirmarSenha });
      }

      // O aceite já abre a sessão na organização do convite.
      await recarregarSessao();
      navigate('/', { replace: true });
    } catch (e) {
      setErro(mensagemDeErro(e, 'Não foi possível aceitar o convite. Verifique os dados e tente novamente.'));
      setEnviando(false);
    }
  }

  if (carregando) {
    return <Spinner bloco rotulo="Validando convite..." />;
  }

  if (erroConvite || !convite) {
    return (
      <div className="container py-5" style={{ maxWidth: 560 }}>
        <div className="alert alert-danger" role="alert">{erroConvite ?? 'Convite não encontrado.'}</div>
        <Link to="/login">Ir para o login</Link>
      </div>
    );
  }

  return (
    <div className="container py-5" style={{ maxWidth: 640 }}>
      <div className="card shadow-sm border-0">
        <div className="card-body p-4">
          <div className="d-flex align-items-center gap-2 mb-4">
            <span className="d-inline-flex align-items-center justify-content-center rounded-3 fw-bold bg-primary text-white px-2 py-1">AO</span>
            <span className="fw-semibold">Action Orange</span>
          </div>

          <h1 className="h4 mb-1">Convite para {convite.organizacaoNome}</h1>
          <p className="text-muted mb-4">
            {convite.contaExistente
              ? 'Você já tem uma conta. Confirme sua senha para entrar nesta organização.'
              : 'Crie seu acesso para entrar nesta organização.'}
          </p>

          <dl className="row small bg-body-tertiary rounded-3 p-3 mb-4">
            <dt className="col-5 col-sm-4">E-mail</dt>
            <dd className="col-7 col-sm-8 text-break">{convite.email}</dd>
            {convite.projetoNome && (
              <>
                <dt className="col-5 col-sm-4">Projeto</dt>
                <dd className="col-7 col-sm-8">{convite.codigoProjeto} - {convite.projetoNome}</dd>
              </>
            )}
            <dt className="col-5 col-sm-4">Perfil</dt>
            <dd className="col-7 col-sm-8">{convite.perfil}</dd>
            <dt className="col-5 col-sm-4">Função</dt>
            <dd className="col-7 col-sm-8">{ROTULO_FUNCAO_PARCEIRO[convite.funcao]}</dd>
            <dt className="col-5 col-sm-4">Contrato</dt>
            <dd className="col-7 col-sm-8 mb-0">{ROTULO_TIPO_CONTRATO[convite.tipoContrato]}</dd>
          </dl>

          <form onSubmit={handleSubmit} className="d-flex flex-column gap-3" noValidate>
            {!convite.contaExistente && (
              <div className="row g-3">
                <div className="col-12 col-md-7">
                  <label className="form-label" htmlFor="convite-nome">Nome</label>
                  <input id="convite-nome" className="form-control" value={nome} maxLength={60} onChange={(e) => setNome(e.target.value)} required disabled={enviando} />
                </div>
                <div className="col-12 col-md-5">
                  <label className="form-label" htmlFor="convite-cpf">CPF</label>
                  <input id="convite-cpf" className="form-control" value={cpf} onChange={(e) => setCpf(maskCpf(e.target.value))} required disabled={enviando} />
                </div>
              </div>
            )}

            <div className="row g-3">
              <div className={convite.contaExistente ? 'col-12' : 'col-12 col-md-6'}>
                <label className="form-label" htmlFor="convite-senha">Senha</label>
                <PasswordInput
                  id="convite-senha"
                  value={senha}
                  onChange={(e) => setSenha(e.target.value)}
                  autoComplete={convite.contaExistente ? 'current-password' : 'new-password'}
                  required
                  disabled={enviando}
                />
              </div>
              {!convite.contaExistente && (
                <div className="col-12 col-md-6">
                  <label className="form-label" htmlFor="convite-confirmar-senha">Confirmar senha</label>
                  <PasswordInput
                    id="convite-confirmar-senha"
                    value={confirmarSenha}
                    onChange={(e) => setConfirmarSenha(e.target.value)}
                    autoComplete="new-password"
                    required
                    disabled={enviando}
                  />
                </div>
              )}
            </div>

            {erro && <div className="alert alert-danger py-2 small mb-0" role="alert">{erro}</div>}

            <div>
              <Button type="submit" disabled={enviando}>
                {enviando ? 'Aceitando...' : convite.contaExistente ? 'Entrar e aceitar convite' : 'Criar conta e aceitar convite'}
              </Button>
            </div>
          </form>
        </div>
      </div>
    </div>
  );
}
