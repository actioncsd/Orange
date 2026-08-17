import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import { CampoTexto } from '../../../../shared/components/CampoTexto/CampoTexto';
import { useFormValidation } from '../../../../shared/hooks/useFormValidation';
import type { CreateContaInput } from '../../../../shared/services/contasService';
import type { Conta } from '../../../../shared/types/Conta';
import { cnpjErrorMessage, maskCnpj } from '../../../../shared/utils/cnpj';
import { emailErrorMessage } from '../../../../shared/utils/emailValidation';

export type ContaFormValues = Omit<CreateContaInput, 'organizacaoId'>;

interface ContaFormProps {
  valoresIniciais?: Conta;
  salvando?: boolean;
  onSubmit: (values: ContaFormValues) => void;
  onCancelar: () => void;
}

const CAMPOS_SIMPLES: Array<{ nome: keyof ContaFormValues; label: string; maxLength?: number }> = [
  { nome: 'nome', label: 'Nome', maxLength: 40 },
  { nome: 'razaoSocial', label: 'Razão Social', maxLength: 40 },
  { nome: 'endereco', label: 'Endereço', maxLength: 50 },
  { nome: 'bairro', label: 'Bairro', maxLength: 20 },
  { nome: 'cidade', label: 'Cidade', maxLength: 20 },
  { nome: 'cep', label: 'CEP' },
  { nome: 'telefone', label: 'Telefone' },
];

const VALORES_INICIAIS: ContaFormValues = {
  cnpj: '', nome: '', razaoSocial: '', endereco: '', bairro: '', cidade: '', cep: '', uf: '', email: '', telefone: '',
};

function validarConta(valores: ContaFormValues, ehEdicao: boolean): Partial<Record<keyof ContaFormValues, string>> {
  const erros: Partial<Record<keyof ContaFormValues, string>> = {};

  if (!ehEdicao) {
    const erroCnpj = cnpjErrorMessage(valores.cnpj);
    if (erroCnpj) erros.cnpj = erroCnpj;
  }

  for (const { nome, label, maxLength } of CAMPOS_SIMPLES) {
    if (!valores[nome].trim()) erros[nome] = `${label} é obrigatório.`;
    else if (maxLength && valores[nome].length > maxLength) erros[nome] = `${label} não pode exceder ${maxLength} caracteres.`;
  }

  if (!valores.uf.trim()) erros.uf = 'UF é obrigatória.';
  else if (valores.uf.length !== 2) erros.uf = 'UF deve conter 2 letras.';

  const erroEmail = emailErrorMessage(valores.email);
  if (erroEmail) erros.email = erroEmail;

  return erros;
}

export function ContaForm({ valoresIniciais, salvando = false, onSubmit, onCancelar }: ContaFormProps) {
  const ehEdicao = !!valoresIniciais;
  const [valores, setValores] = useState<ContaFormValues>(valoresIniciais ?? VALORES_INICIAIS);
  const { erroDe, marcarTocado, validarTudo, revalidar } = useFormValidation<ContaFormValues>(
    (v) => validarConta(v, ehEdicao),
  );

  function setCampo(nome: keyof ContaFormValues, valor: string) {
    const novos = { ...valores, [nome]: valor };
    setValores(novos);
    revalidar(novos);
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (validarTudo(valores)) onSubmit(valores);
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        <CampoTexto
          label="CNPJ"
          aria-label="CNPJ"
          value={valores.cnpj}
          onChange={(e) => setCampo('cnpj', maskCnpj(e.target.value))}
          onBlur={() => marcarTocado('cnpj')}
          erro={erroDe('cnpj')}
          maxLength={18}
          placeholder="00.000.000/0000-00"
          disabled={ehEdicao}
        />

        {CAMPOS_SIMPLES.map(({ nome, label, maxLength }) => (
          <CampoTexto
            key={nome}
            label={label}
            aria-label={label}
            value={valores[nome]}
            maxLength={maxLength}
            onChange={(e) => setCampo(nome, e.target.value)}
            onBlur={() => marcarTocado(nome)}
            erro={erroDe(nome)}
          />
        ))}

        <CampoTexto
          label="UF"
          aria-label="UF"
          value={valores.uf}
          maxLength={2}
          onChange={(e) => setCampo('uf', e.target.value.toUpperCase())}
          onBlur={() => marcarTocado('uf')}
          erro={erroDe('uf')}
        />

        <CampoTexto
          label="Email"
          aria-label="Email"
          type="email"
          value={valores.email}
          onChange={(e) => setCampo('email', e.target.value)}
          onBlur={() => marcarTocado('email')}
          erro={erroDe('email')}
        />
      </div>

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando}>
          {salvando ? 'Salvando...' : ehEdicao ? 'Salvar alterações' : 'Cadastrar Conta'}
        </Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}
