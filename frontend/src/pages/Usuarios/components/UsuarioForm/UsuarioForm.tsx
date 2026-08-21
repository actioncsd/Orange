import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import { PasswordInput } from '../../../../shared/components/PasswordInput/PasswordInput';
import { PERFIS } from '../../../../shared/types/Auth';
import type { Perfil } from '../../../../shared/types/Auth';
import type { Parceiro } from '../../../../shared/types/Parceiro';
import type { Usuario } from '../../../../shared/services/usuariosService';
import { emailErrorMessage } from '../../../../shared/utils/emailValidation';

export interface UsuarioFormValues {
  parceiroId: string | null;
  nome: string;
  email: string;
  senha: string;
  perfil: Perfil;
}

interface UsuarioFormProps {
  parceiros: Parceiro[];
  valoresIniciais?: Usuario;
  salvando?: boolean;
  onSubmit: (values: UsuarioFormValues) => void;
  onCancelar: () => void;
}

const PERFIS_QUE_EXIGEM_PARCEIRO: Perfil[] = ['Gestor', 'Colaborador'];

export function UsuarioForm({ parceiros, valoresIniciais, salvando = false, onSubmit, onCancelar }: UsuarioFormProps) {
  const ehEdicao = !!valoresIniciais;
  const [nome, setNome] = useState(valoresIniciais?.nome ?? '');
  const [email, setEmail] = useState(valoresIniciais?.email ?? '');
  const [senha, setSenha] = useState('');
  const [perfil, setPerfil] = useState<Perfil>(valoresIniciais?.perfil ?? 'Colaborador');
  const [parceiroId, setParceiroId] = useState(valoresIniciais?.parceiroId ?? '');
  const [buscaParceiro, setBuscaParceiro] = useState('');
  const [erro, setErro] = useState<string | null>(null);

  const exigeParceiro = PERFIS_QUE_EXIGEM_PARCEIRO.includes(perfil);

  const termo = buscaParceiro.trim().toLowerCase();
  const parceirosFiltrados = termo
    ? parceiros.filter((p) => p.nome.toLowerCase().includes(termo) || p.cpf.includes(termo))
    : parceiros;

  function handleSelecionarParceiro(id: string) {
    setParceiroId(id);
    const parceiro = parceiros.find((p) => p.id === id);
    if (parceiro && !ehEdicao) {
      setNome(parceiro.nome);
    }
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!nome.trim()) return;

    if (!ehEdicao) {
      const erroEmail = emailErrorMessage(email);
      if (erroEmail) {
        setErro(erroEmail);
        return;
      }

      if (senha.length < 8) {
        setErro('Senha deve ter no mínimo 8 caracteres.');
        return;
      }
    }

    if (exigeParceiro && !parceiroId) {
      setErro('Selecione o parceiro vinculado.');
      return;
    }

    setErro(null);
    onSubmit({
      nome: nome.trim(),
      email: email.trim(),
      senha,
      perfil,
      parceiroId: exigeParceiro ? parceiroId : null,
    });

    if (!ehEdicao) {
      setNome('');
      setEmail('');
      setSenha('');
      setParceiroId('');
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        {exigeParceiro && (
          <>
            <div>
              <label className="form-label">Buscar parceiro (nome ou CPF)</label>
              <input
                className="form-control"
                aria-label="Buscar parceiro por nome ou CPF"
                value={buscaParceiro}
                onChange={(e) => setBuscaParceiro(e.target.value)}
                placeholder="Digite para buscar..."
              />
            </div>

            <div>
              <label className="form-label">Parceiro vinculado</label>
              <select
                className="form-select"
                aria-label="Parceiro vinculado"
                value={parceiroId}
                onChange={(e) => handleSelecionarParceiro(e.target.value)}
                required
              >
                <option value="">Selecione...</option>
                {parceirosFiltrados.map((parceiro) => (
                  <option key={parceiro.id} value={parceiro.id}>
                    {parceiro.nome} — {parceiro.cpf}
                  </option>
                ))}
              </select>
            </div>
          </>
        )}

        <div>
          <label className="form-label">Nome</label>
          <input className="form-control" aria-label="Nome do usuário" value={nome} onChange={(e) => setNome(e.target.value)} required />
        </div>

        <div>
          <label className="form-label">Email de acesso</label>
          <input
            className="form-control"
            aria-label="Email do usuário"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            disabled={ehEdicao}
            required
          />
        </div>

        {!ehEdicao && (
          <div>
            <label className="form-label">Senha provisória</label>
            <PasswordInput aria-label="Senha do usuário" minLength={8} value={senha} onChange={(e) => setSenha(e.target.value)} required />
          </div>
        )}

        <div>
          <label className="form-label">Perfil</label>
          <select className="form-select" aria-label="Perfil" value={perfil} onChange={(e) => setPerfil(e.target.value as Perfil)}>
            {PERFIS.map((p) => (
              <option key={p} value={p}>
                {p}
              </option>
            ))}
          </select>
        </div>
      </div>

      {erro && <p className="alert alert-danger py-2 small mt-3 mb-0">{erro}</p>}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando}>{salvando ? 'Salvando...' : ehEdicao ? 'Salvar alterações' : 'Criar Usuário'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}
