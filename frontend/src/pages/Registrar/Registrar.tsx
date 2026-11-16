import { useRef, useState } from 'react';
import type { FormEvent, InputHTMLAttributes } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Button } from '../../shared/components/Button/Button';
import { PasswordInput } from '../../shared/components/PasswordInput/PasswordInput';
import { authService } from '../../shared/services/authService';
import { useAuth } from '../../shared/context/AuthContext';
import { maskCnpj } from '../../shared/utils/cnpj';
import {
  TAMANHO_MAXIMO, VALORES_INICIAIS, interpretarErroDoServidor, primeiroCampoComErro, validarCampo, validarTodos,
} from './cadastroValidacao';
import type { CampoCadastro, ErrosCampos, FormState } from './cadastroValidacao';
import styles from './Registrar.module.css';

const IDS: Record<CampoCadastro, string> = {
  nomeAdministrador: 'reg-nome',
  emailAdministrador: 'reg-email',
  senha: 'reg-senha',
  nomeOrganizacao: 'reg-organizacao',
  cnpj: 'reg-cnpj',
};

type AtributosDoInput = Pick<InputHTMLAttributes<HTMLInputElement>, 'type' | 'maxLength' | 'placeholder' | 'autoComplete' | 'inputMode'>;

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
      // Só os 5 campos obrigatórios; razão social, e-mail da organização e % imposto recebem os valores iniciais no back.
      await authService.cadastrarOrganizacao({
        nomeAdministrador: valores.nomeAdministrador.trim(),
        emailAdministrador: valores.emailAdministrador.trim(),
        senha: valores.senha,
        nome: valores.nomeOrganizacao.trim(),
        cnpj: valores.cnpj,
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

  function propsDoCampo(campo: CampoCadastro) {
    return {
      id: IDS[campo],
      'aria-invalid': erros[campo] ? true : undefined,
      'aria-describedby': erros[campo] ? `${IDS[campo]}-erro` : undefined,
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

  function renderTexto(campo: CampoCadastro, rotulo: string, atributos: AtributosDoInput = {}, transformar?: (v: string) => string) {
    return (
      <div>
        <label className="form-label" htmlFor={IDS[campo]}>{rotulo}</label>
        <input
          {...propsDoCampo(campo)}
          {...atributos}
          className={erros[campo] ? 'form-control is-invalid' : 'form-control'}
          value={valores[campo]}
          onChange={(e) => setCampo(campo, transformar ? transformar(e.target.value) : e.target.value)}
        />
        {renderErro(campo)}
      </div>
    );
  }

  return (
    <div className={`${styles.container} d-flex align-items-center justify-content-center p-3`}>
      <div className={styles.cartao}>
        <Link to="/" className="d-inline-block small mb-3">← Voltar ao início</Link>

        <form className="card shadow-sm border-0 p-4 p-sm-5" onSubmit={handleSubmit} noValidate>
          <h1 className="h4 mb-1">Criar conta</h1>
          <p className="text-muted small mb-4">Leva menos de 1 minuto.</p>

          <fieldset className="d-flex flex-column gap-3 mb-4">
            <legend className="fs-6 fw-semibold mb-3">Seus dados</legend>
            {renderTexto('nomeAdministrador', 'Seu nome', { autoComplete: 'name', maxLength: TAMANHO_MAXIMO.nomeAdministrador })}
            {renderTexto('emailAdministrador', 'E-mail', { type: 'email', autoComplete: 'email', inputMode: 'email' })}
            <div>
              <label className="form-label" htmlFor={IDS.senha}>Senha</label>
              <PasswordInput
                {...propsDoCampo('senha')}
                autoComplete="new-password"
                className={erros.senha ? 'is-invalid' : ''}
                value={valores.senha}
                onChange={(e) => setCampo('senha', e.target.value)}
              />
              {renderErro('senha')}
            </div>
          </fieldset>

          <fieldset className="d-flex flex-column gap-3 mb-4">
            <legend className="fs-6 fw-semibold mb-3">Sua organização</legend>
            {renderTexto('nomeOrganizacao', 'Nome da organização', { autoComplete: 'organization', maxLength: TAMANHO_MAXIMO.nomeOrganizacao })}
            {renderTexto('cnpj', 'CNPJ', { maxLength: 18, placeholder: '00.000.000/0000-00' }, maskCnpj)}
          </fieldset>

          {erroGeral && <p role="alert" className="alert alert-danger py-2 small">{erroGeral}</p>}

          <Button type="submit" disabled={carregando} className="w-100">
            {carregando ? 'Criando…' : 'Criar conta'}
          </Button>

          <p className="text-center text-muted small mt-4 mb-0">
            Já tem conta? <Link to="/login">Entrar</Link>
          </p>
        </form>
      </div>
    </div>
  );
}
