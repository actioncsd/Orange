import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Button } from '../../shared/components/Button/Button';
import { PasswordInput } from '../../shared/components/PasswordInput/PasswordInput';
import { authService } from '../../shared/services/authService';
import { useAuth } from '../../shared/context/AuthContext';
import { cnpjErrorMessage, maskCnpj } from '../../shared/utils/cnpj';
import { emailErrorMessage } from '../../shared/utils/emailValidation';
import styles from './Registrar.module.css';

interface FormState {
  cnpj: string;
  nomeOrganizacao: string;
  razaoSocial: string;
  endereco: string;
  bairro: string;
  cidade: string;
  cep: string;
  uf: string;
  emailOrganizacao: string;
  telefone: string;
  percentualImposto: string;
  nomeAdministrador: string;
  emailAdministrador: string;
  senha: string;
}

const VALORES_INICIAIS: FormState = {
  cnpj: '', nomeOrganizacao: '', razaoSocial: '', endereco: '', bairro: '', cidade: '', cep: '', uf: '',
  emailOrganizacao: '', telefone: '', percentualImposto: '', nomeAdministrador: '', emailAdministrador: '', senha: '',
};

export function Registrar() {
  const navigate = useNavigate();
  const { recarregarSessao } = useAuth();
  const [valores, setValores] = useState<FormState>(VALORES_INICIAIS);
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  function setCampo(nome: keyof FormState, valor: string) {
    setValores((atual) => ({ ...atual, [nome]: valor }));
  }

  function validar(): string | null {
    const erroCnpj = cnpjErrorMessage(valores.cnpj);
    if (erroCnpj) return `CNPJ: ${erroCnpj}`;

    const erroEmailOrg = emailErrorMessage(valores.emailOrganizacao);
    if (erroEmailOrg) return `Email da organização: ${erroEmailOrg}`;

    const erroEmailAdmin = emailErrorMessage(valores.emailAdministrador);
    if (erroEmailAdmin) return `Email do administrador: ${erroEmailAdmin}`;

    if (valores.senha.length < 8) return 'Senha deve ter no mínimo 8 caracteres.';

    return null;
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setErro(null);

    const erroValidacao = validar();
    if (erroValidacao) {
      setErro(erroValidacao);
      return;
    }

    setCarregando(true);
    try {
      await authService.cadastrarOrganizacao({
        cnpj: valores.cnpj,
        nome: valores.nomeOrganizacao,
        razaoSocial: valores.razaoSocial,
        endereco: valores.endereco,
        bairro: valores.bairro,
        cidade: valores.cidade,
        cep: valores.cep,
        uf: valores.uf,
        email: valores.emailOrganizacao,
        telefone: valores.telefone,
        percentualImposto: Number(valores.percentualImposto),
        nomeAdministrador: valores.nomeAdministrador,
        emailAdministrador: valores.emailAdministrador,
        senha: valores.senha,
      });

      // O cadastro já abre a sessão do administrador na organização criada.
      await recarregarSessao();
      navigate('/', { replace: true });
    } catch {
      setErro('Não foi possível concluir o cadastro. Verifique os dados informados.');
    } finally {
      setCarregando(false);
    }
  }

  return (
    <div className={`${styles.container} d-flex align-items-center justify-content-center p-3`}>
      <form className="card shadow-sm border-0 p-4 p-sm-5" style={{ maxWidth: 680, width: '100%' }} onSubmit={handleSubmit}>
        <h1 className="h4">Criar organização</h1>
        <p className="text-muted small mb-4">Cadastre sua empresa e o primeiro administrador.</p>

        <fieldset className="border rounded-3 p-3 p-sm-4 mb-4">
          <legend className="float-none w-auto px-2 fs-6 text-muted">Organização</legend>
          <div className="row row-cols-1 row-cols-md-2 g-3">
            <div>
              <label className="form-label" htmlFor="reg-cnpj">CNPJ</label>
              <input
                id="reg-cnpj"
                aria-label="CNPJ"
                className="form-control"
                value={valores.cnpj}
                onChange={(e) => setCampo('cnpj', maskCnpj(e.target.value))}
                maxLength={18}
                placeholder="00.000.000/0000-00"
                required
              />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-nome">Nome</label>
              <input id="reg-nome" aria-label="Nome da Organização" className="form-control" value={valores.nomeOrganizacao} onChange={(e) => setCampo('nomeOrganizacao', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-razao">Razão Social</label>
              <input id="reg-razao" aria-label="Razão Social" className="form-control" value={valores.razaoSocial} onChange={(e) => setCampo('razaoSocial', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-endereco">Endereço</label>
              <input id="reg-endereco" aria-label="Endereço" className="form-control" value={valores.endereco} onChange={(e) => setCampo('endereco', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-bairro">Bairro</label>
              <input id="reg-bairro" aria-label="Bairro" className="form-control" value={valores.bairro} onChange={(e) => setCampo('bairro', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-cidade">Cidade</label>
              <input id="reg-cidade" aria-label="Cidade" className="form-control" value={valores.cidade} onChange={(e) => setCampo('cidade', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-cep">CEP</label>
              <input id="reg-cep" aria-label="CEP" className="form-control" value={valores.cep} onChange={(e) => setCampo('cep', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-uf">UF</label>
              <input id="reg-uf" aria-label="UF" className="form-control" value={valores.uf} maxLength={2} onChange={(e) => setCampo('uf', e.target.value.toUpperCase())} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-email-org">Email</label>
              <input id="reg-email-org" aria-label="Email da Organização" className="form-control" type="email" value={valores.emailOrganizacao} onChange={(e) => setCampo('emailOrganizacao', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-telefone">Telefone</label>
              <input id="reg-telefone" aria-label="Telefone" className="form-control" value={valores.telefone} onChange={(e) => setCampo('telefone', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-imposto">% Imposto</label>
              <input
                id="reg-imposto"
                aria-label="Percentual de Imposto"
                className="form-control"
                type="number"
                min="0"
                max="100"
                step="0.01"
                value={valores.percentualImposto}
                onChange={(e) => setCampo('percentualImposto', e.target.value)}
                required
              />
            </div>
          </div>
        </fieldset>

        <fieldset className="border rounded-3 p-3 p-sm-4 mb-4">
          <legend className="float-none w-auto px-2 fs-6 text-muted">Administrador</legend>
          <div className="row row-cols-1 row-cols-md-2 g-3">
            <div>
              <label className="form-label" htmlFor="reg-nome-admin">Nome</label>
              <input id="reg-nome-admin" aria-label="Nome do Administrador" className="form-control" value={valores.nomeAdministrador} onChange={(e) => setCampo('nomeAdministrador', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-email-admin">Email de acesso</label>
              <input id="reg-email-admin" aria-label="Email do Administrador" className="form-control" type="email" value={valores.emailAdministrador} onChange={(e) => setCampo('emailAdministrador', e.target.value)} required />
            </div>
            <div>
              <label className="form-label" htmlFor="reg-senha">Senha</label>
              <PasswordInput id="reg-senha" aria-label="Senha do Administrador" minLength={8} value={valores.senha} onChange={(e) => setCampo('senha', e.target.value)} required />
            </div>
          </div>
        </fieldset>

        {erro && <p className="alert alert-danger py-2 small">{erro}</p>}

        <Button type="submit" disabled={carregando}>
          {carregando ? 'Criando...' : 'Criar organização'}
        </Button>

        <p className="text-center text-muted small mt-4 mb-0">
          Já tem uma conta? <Link to="/login">Entrar</Link>
        </p>
      </form>
    </div>
  );
}
