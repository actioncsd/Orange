import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../shared/context/AuthContext';
import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Button } from '../../shared/components/Button/Button';
import {
    convitesParceirosService,
    type ConviteParceiroValidado,
    type AceitarConviteParceiroInput,
} from '../../shared/services/convitesParceirosService';
import {
    TIPOS_CONTRATO,
    FUNCOES_PARCEIRO,
    ROTULO_TIPO_CONTRATO,
    ROTULO_FUNCAO_PARCEIRO,
} from '../../shared/types/Parceiro';
import { maskCpf } from '../../shared/utils/cpf';
import { FiEye, FiEyeOff } from 'react-icons/fi';

export function CadastroParceiro() {
    const [searchParams] = useSearchParams();
    const navigate = useNavigate();
    const { autenticarComResultado } = useAuth();

    const token = searchParams.get('token');

    const [convite, setConvite] = useState<ConviteParceiroValidado | null>(null);
    const [carregando, setCarregando] = useState(true);
    const [erro, setErro] = useState('');

    const [nome, setNome] = useState('');
    const [cpf, setCpf] = useState('');
    const [tipoContrato, setTipoContrato] =
        useState<AceitarConviteParceiroInput['tipoContrato']>('CltPj8Horas');
    const [funcao, setFuncao] =
        useState<AceitarConviteParceiroInput['funcao']>('Administrativo');
    const [custoHora, setCustoHora] = useState('');
    const [senha, setSenha] = useState('');
    const [confirmarSenha, setConfirmarSenha] = useState('');
    const [mostrarSenha, setMostrarSenha] = useState(false);
    const [mostrarConfirmarSenha, setMostrarConfirmarSenha] = useState(false);
    const [enviando, setEnviando] = useState(false);

    useEffect(() => {
        async function validarConvite() {
            if (!token) {
                setErro('Convite inválido ou token não informado.');
                setCarregando(false);
                return;
            }

            try {
                const resultado = await convitesParceirosService.validar(token);
                setConvite(resultado);
            } catch (error: any) {
                setErro(
                    error?.response?.data?.error ??
                    'Não foi possível validar o convite.',
                );
            } finally {
                setCarregando(false);
            }
        }

        validarConvite();
    }, [token]);

    async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!token) {
            setErro('Convite inválido.');
            return;
        }

        if (senha !== confirmarSenha) {
            setErro('As senhas não coincidem.');
            return;
        }

        try {
            setEnviando(true);
            setErro('');

            const resultado = await convitesParceirosService.aceitar({
                token,
                nome: nome.trim(),
                cpf: cpf.trim(),
                tipoContrato,
                funcao,
                custoHora: Number(custoHora),
                senha,
                confirmarSenha,
            });

            autenticarComResultado(resultado);
            navigate('/');

            // A autenticação/redirect será integrada no próximo passo.
        } catch (error: any) {
            const data = error?.response?.data;

            if (data?.errors) {
                const mensagens = Object.values(data.errors)
                    .flat()
                    .filter(
                        (mensagem): mensagem is string =>
                            typeof mensagem === 'string',
                    );

                if (mensagens.length > 0) {
                    setErro(mensagens.join(' '));
                    return;
                }
            }

            if (data?.detail) {
                setErro(data.detail);
                return;
            }

            if (data?.error) {
                setErro(data.error);
                return;
            }

            if (data?.title) {
                setErro(data.title);
                return;
            }

            setErro(
                'Não foi possível concluir o cadastro. Verifique os dados informados e tente novamente.',
            );
        } finally {
            setEnviando(false);
        }
    }

    if (carregando) {
        return (
            <div className="container py-5">
                <div className="text-center">
                    <p className="text-muted mb-0">Validando convite...</p>
                </div>
            </div>
        );
    }

    if (erro && !convite) {
        return (
            <div className="container py-5">
                <div className="alert alert-danger" role="alert">
                    {erro}
                </div>
            </div>
        );
    }

    if (!convite) {
        return null;
    }

    return (
        <div className="container py-5">
            <div className="row justify-content-center">
                <div className="col-12 col-lg-8">
                    <div className="card shadow-sm">
                        <div className="card-body p-4">
                            <div className="mb-4">
                                <div className="d-flex align-items-center gap-2 mb-4">
                                    <span className="d-inline-flex align-items-center justify-content-center rounded-3 fw-bold flex-shrink-0 bg-primary text-white px-2 py-1">
                                        AO
                                    </span>
                                    <span className="fw-semibold">Action Orange</span>
                                </div>

                                <h1 className="h3 mb-2">Cadastro de Parceiro</h1>
                                <p className="text-muted mb-0">
                                    Preencha seus dados para concluir seu cadastro.
                                </p>
                            </div>

                            <div className="alert alert-info">
                                <div>
                                    <strong>Projeto:</strong> {convite.projetoNome}
                                </div>
                                <div>
                                    <strong>Código:</strong> {convite.codigoProjeto}
                                </div>
                                <div>
                                    <strong>E-mail:</strong> {convite.email}
                                </div>
                            </div>

                            {erro && (
                                <div className="alert alert-danger" role="alert">
                                    {erro}
                                </div>
                            )}

                            <form onSubmit={handleSubmit}>
                                <div className="row g-3">
                                    <div className="col-12">
                                        <label className="form-label" htmlFor="nome-parceiro">
                                            Nome
                                        </label>
                                        <input
                                            id="nome-parceiro"
                                            type="text"
                                            className="form-control"
                                            value={nome}
                                            onChange={(event) => setNome(event.target.value)}
                                            required
                                            disabled={enviando}
                                        />
                                    </div>

                                    <div className="col-12 col-md-6">
                                        <label className="form-label" htmlFor="cpf-parceiro">
                                            CPF
                                        </label>
                                        <input
                                            id="cpf-parceiro"
                                            type="text"
                                            className="form-control"
                                            value={cpf}
                                            onChange={(event) => setCpf(maskCpf(event.target.value))}
                                            required
                                            disabled={enviando}
                                        />
                                    </div>

                                    <div className="col-12 col-md-6">
                                        <label className="form-label" htmlFor="custo-hora">
                                            Custo por hora
                                        </label>
                                        <input
                                            id="custo-hora"
                                            type="number"
                                            className="form-control"
                                            value={custoHora}
                                            onChange={(event) => setCustoHora(event.target.value)}
                                            min="0"
                                            step="0.01"
                                            required
                                            disabled={enviando}
                                        />
                                    </div>

                                    <div className="col-12 col-md-6">
                                        <label className="form-label" htmlFor="tipo-contrato">
                                            Tipo de contrato
                                        </label>
                                        <select
                                            id="tipo-contrato"
                                            className="form-select"
                                            value={tipoContrato}
                                            onChange={(event) =>
                                                setTipoContrato(
                                                    event.target
                                                        .value as AceitarConviteParceiroInput['tipoContrato'],
                                                )
                                            }
                                            required
                                            disabled={enviando}
                                        >
                                            {TIPOS_CONTRATO.map((tipo) => (
                                                <option key={tipo} value={tipo}>
                                                    {ROTULO_TIPO_CONTRATO[tipo]}
                                                </option>
                                            ))}
                                        </select>
                                    </div>

                                    <div className="col-12 col-md-6">
                                        <label className="form-label" htmlFor="funcao-parceiro">
                                            Função
                                        </label>
                                        <select
                                            id="funcao-parceiro"
                                            className="form-select"
                                            value={funcao}
                                            onChange={(event) =>
                                                setFuncao(
                                                    event.target
                                                        .value as AceitarConviteParceiroInput['funcao'],
                                                )
                                            }
                                            required
                                            disabled={enviando}
                                        >
                                            {FUNCOES_PARCEIRO.map((item) => (
                                                <option key={item} value={item}>
                                                    {ROTULO_FUNCAO_PARCEIRO[item]}
                                                </option>
                                            ))}
                                        </select>
                                    </div>

                                    <div className="col-12 col-md-6">
                                        <label className="form-label" htmlFor="senha-parceiro">
                                            Senha
                                        </label>

                                        <div className="input-group">
                                            <input
                                                id="senha-parceiro"
                                                type={mostrarSenha ? 'text' : 'password'}
                                                className="form-control"
                                                value={senha}
                                                onChange={(event) => setSenha(event.target.value)}
                                                required
                                                disabled={enviando}
                                            />
                                            <button
                                                type="button"
                                                className="btn btn-outline-secondary"
                                                onClick={() => setMostrarSenha((visivel) => !visivel)}
                                                disabled={enviando}
                                                aria-label={mostrarSenha ? 'Ocultar senha' : 'Mostrar senha'}
                                                title={mostrarSenha ? 'Ocultar senha' : 'Mostrar senha'}
                                            >
                                                {mostrarSenha ? <FiEyeOff /> : <FiEye />}
                                            </button>
                                        </div>
                                    </div>

                                    <div className="col-12 col-md-6">
                                        <label
                                            className="form-label"
                                            htmlFor="confirmar-senha-parceiro"
                                        >
                                            Confirmar senha
                                        </label>

                                        <div className="input-group">
                                            <input
                                                id="confirmar-senha-parceiro"
                                                type={mostrarConfirmarSenha ? 'text' : 'password'}
                                                className="form-control"
                                                value={confirmarSenha}
                                                onChange={(event) =>
                                                    setConfirmarSenha(event.target.value)
                                                }
                                                required
                                                disabled={enviando}
                                            />
                                            <button
                                                type="button"
                                                className="btn btn-outline-secondary"
                                                onClick={() =>
                                                    setMostrarConfirmarSenha((visivel) => !visivel)
                                                }
                                                disabled={enviando}
                                                aria-label={
                                                    mostrarConfirmarSenha
                                                        ? 'Ocultar confirmação de senha'
                                                        : 'Mostrar confirmação de senha'
                                                }
                                                title={
                                                    mostrarConfirmarSenha
                                                        ? 'Ocultar confirmação de senha'
                                                        : 'Mostrar confirmação de senha'
                                                }
                                            >
                                                {mostrarConfirmarSenha ? <FiEyeOff /> : <FiEye />}
                                            </button>
                                        </div>
                                    </div>
                                </div>

                                <div className="mt-4">
                                    <Button type="submit" disabled={enviando}>
                                        {enviando
                                            ? 'Concluindo cadastro...'
                                            : 'Concluir cadastro'}
                                    </Button>
                                </div>
                            </form>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    );
}