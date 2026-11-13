import { useRef, useState } from 'react';
import type { FormEvent, ReactNode } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Button } from '../../shared/components/Button/Button';
import { PasswordInput } from '../../shared/components/PasswordInput/PasswordInput';
import { authService } from '../../shared/services/authService';
import { useAuth } from '../../shared/context/AuthContext';
import { maskCnpj } from '../../shared/utils/cnpj';
import {
  VALORES_INICIAIS, interpretarErroDoServidor, primeiroCampoComErro, validarCampo, validarTodos,
} from './cadastroValidacao';
import type { CampoCadastro, ErrosCampos, FormState } from './cadastroValidacao';
import styles from './Registrar.module.css';

const IDS: Record<CampoCadastro, string> = {
  cnpj: 'reg-cnpj',
  nomeOrganizacao: 'reg-nome',
  razaoSocial: 'reg-razao',
  endereco: 'reg-endereco',
  bairro: 'reg-bairro',
  cidade: 'reg-cidade',
  cep: 'reg-cep',
  uf: 'reg-uf',
  emailOrganizacao: 'reg-email-org',
  telefone: 'reg-telefone',
  percentualImposto: 'reg-imposto',
  nomeAdministrador: 'reg-nome-admin',
  emailAdministrador: 'reg-email-admin',
  senha: 'reg-senha',
};

export function Registrar() {
  const navigate = useNavigate();
  const { recarregarSessao } = useAuth();
  const [valores, setValores] = useState<FormState>(VALORES_INICIAIS);
  const [erros, setErros] = useState<ErrosCampos>({});
  const [erroGeral, setErroGeral] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);
  // O estado só atualiza na próxima renderização; a ref barra o segundo clique do duplo clique.
  const enviandoRef = useRef(false);

  function setCampo(campo: CampoCadastro, valor: string) {
    setValores((atual) => ({ ...atual, [campo]: valor }));
    // O erro (inclusive o vindo do servidor) some assim que a pessoa começa a corrigir o campo.
    setErros((atual) => {
      if (!atual[campo]) return atual;
      const { [campo]: _removido, ...restante } = atual;
      return restante;
    });
  }

  function validarAoSair(campo: CampoCadastro) {
    const erro = validarCampo(campo, valores);
    setErros((atual) => {
      if (!erro && !atual[campo]) return atual;
      const proximo = { ...atual };
      if (erro) proximo[campo] = erro;
      else delete proximo[campo];
      return proximo;
    });
  }

  function focarPrimeiroErro(comErro: ErrosCampos) {
    const campo = primeiroCampoComErro(comErro);
    if (campo) document.getElementById(IDS[campo])?.focus();
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (enviandoRef.current) return;

    setErroGeral(null);
    const errosLocais = validarTodos(valores);
    if (Object.keys(errosLocais).length > 0) {
      setErros(errosLocais);
      focarPrimeiroErro(errosLocais);
      return;
    }

    enviandoRef.current = true;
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
    } catch (erro) {
      const { campos, geral } = interpretarErroDoServidor(erro);
      setErros(campos);
      setErroGeral(geral);
      // Os campos continuam preenchidos (inclusive a senha); só o foco vai para o primeiro erro.
      setCarregando(false);
      enviandoRef.current = false;
      // Espera o React exibir o erro e liberar o campo antes de focar.
      setTimeout(() => focarPrimeiroErro(campos), 0);
    }
  }

  function dicaDoErro(campo: CampoCadastro) {
    return erros[campo] ? `${IDS[campo]}-erro` : undefined;
  }

  function propsDoCampo(campo: CampoCadastro) {
    return {
      id: IDS[campo],
      'aria-invalid': erros[campo] ? true : undefined,
      'aria-describedby': dicaDoErro(campo),
      'aria-required': true,
      onBlur: () => validarAoSair(campo),
    } as const;
  }

  function renderErro(campo: CampoCadastro) {
    const erro = erros[campo];
    if (!erro) return null;

    return (
      <div id={`${IDS[campo]}-erro`} className="text-danger small mt-1">
        {erro.mensagem}
        {erro.linkEntrar && <> <Link to="/login">Entrar</Link>?</>}
      </div>
    );
  }

  function classeDoCampo(campo: CampoCadastro) {
    return erros[campo] ? 'form-control is-invalid' : 'form-control';
  }

  function renderTexto(
    campo: CampoCadastro,
    rotulo: string,
    rotuloAcessivel: string,
    extras: { type?: string; maxLength?: number; placeholder?: string; min?: string; max?: string; step?: string; transformar?: (v: string) => string } = {},
  ): ReactNode {
    const { transformar, ...atributos } = extras;
    return (
      <div>
        <label className="form-label" htmlFor={IDS[campo]}>{rotulo}</label>
        <input
          {...propsDoCampo(campo)}
          {...atributos}
          aria-label={rotuloAcessivel}
          className={classeDoCampo(campo)}
          value={valores[campo]}
          onChange={(e) => setCampo(campo, transformar ? transformar(e.target.value) : e.target.value)}
        />
        {renderErro(campo)}
      </div>
    );
  }

  return (
    <div className={`${styles.container} d-flex align-items-center justify-content-center p-3`}>
      <form className="card shadow-sm border-0 p-4 p-sm-5" style={{ maxWidth: 680, width: '100%' }} onSubmit={handleSubmit} noValidate>
        <h1 className="h4">Criar organização</h1>
        <p className="text-muted small mb-4">Cadastre sua empresa e o primeiro administrador.</p>

        <fieldset className="border rounded-3 p-3 p-sm-4 mb-4">
          <legend className="float-none w-auto px-2 fs-6 text-muted">Organização</legend>
          <div className="row row-cols-1 row-cols-md-2 g-3">
            {renderTexto('cnpj', 'CNPJ', 'CNPJ', { maxLength: 18, placeholder: '00.000.000/0000-00', transformar: maskCnpj })}
            {renderTexto('nomeOrganizacao', 'Nome', 'Nome da Organização')}
            {renderTexto('razaoSocial', 'Razão Social', 'Razão Social')}
            {renderTexto('endereco', 'Endereço', 'Endereço')}
            {renderTexto('bairro', 'Bairro', 'Bairro')}
            {renderTexto('cidade', 'Cidade', 'Cidade')}
            {renderTexto('cep', 'CEP', 'CEP')}
            {renderTexto('uf', 'UF', 'UF', { maxLength: 2, transformar: (v) => v.toUpperCase() })}
            {renderTexto('emailOrganizacao', 'Email', 'Email da Organização', { type: 'email' })}
            {renderTexto('telefone', 'Telefone', 'Telefone')}
            {renderTexto('percentualImposto', '% Imposto', 'Percentual de Imposto', { type: 'number', min: '0', max: '100', step: '0.01' })}
          </div>
        </fieldset>

        <fieldset className="border rounded-3 p-3 p-sm-4 mb-4">
          <legend className="float-none w-auto px-2 fs-6 text-muted">Administrador</legend>
          <div className="row row-cols-1 row-cols-md-2 g-3">
            {renderTexto('nomeAdministrador', 'Nome', 'Nome do Administrador')}
            {renderTexto('emailAdministrador', 'Email de acesso', 'Email do Administrador', { type: 'email' })}
            <div>
              <label className="form-label" htmlFor={IDS.senha}>Senha</label>
              <PasswordInput
                {...propsDoCampo('senha')}
                aria-label="Senha do Administrador"
                className={erros.senha ? 'is-invalid' : ''}
                value={valores.senha}
                onChange={(e) => setCampo('senha', e.target.value)}
              />
              {renderErro('senha')}
            </div>
          </div>
        </fieldset>

        {erroGeral && <p role="alert" className="alert alert-danger py-2 small">{erroGeral}</p>}

        <Button type="submit" disabled={carregando}>
          {carregando ? 'Criando…' : 'Criar conta'}
        </Button>

        <p className="text-center text-muted small mt-4 mb-0">
          Já tem uma conta? <Link to="/login">Entrar</Link>
        </p>
      </form>
    </div>
  );
}
