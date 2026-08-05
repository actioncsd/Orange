# Orange

Sistema de Apontamento de Horas dos Consultores e Controle de Custo de Projeto.

Monorepo dividido em `backend` (.NET 10, arquitetura hexagonal) e `frontend` (React + Vite), implementando o domínio descrito em "Especificação de Objetos" e "Regras de Desenvolvimento para o Apontamento de Horas dos Consultores e Controle de custo de projeto".

## Domínio

- **Organização**: cadastro raiz (cliente da Orange), define o `%imposto` aplicado aos projetos.
- **Conta**: empresa cliente contratante, vinculada a uma Organização.
- **Parceiro**: consultor ou administrativo da equipe (Tipo de Contrato: CLT/PJ 8h, Estagiário 6h/4h, Consultor Pontual; Função: Desenvolvedor, Gerente de Projetos, QA, Administrativo, etc.). Administrativos não apontam horas.
- **Projeto**: contratado por uma Conta, com gerente responsável (Parceiro com função Gerente), calculando `Impostos` e `Margem Planejada` automaticamente a partir do `%imposto` da Organização.
- **Planejamento do Projeto**: horas liberadas por Parceiro no Projeto, com custo calculado.
- **Apontamento**: horas diárias lançadas por um Parceiro em um Projeto. Não permite datas futuras. Um endpoint de resumo (`/api/apontamentos/resumo-dia`) valida se o total de horas do dia atinge a carga horária contratada (8h / 6h / 4h), replicando a regra de negócio da especificação.

## Estrutura

```
.
├── backend/            # .NET 10 — arquitetura hexagonal (Domain, Application, Infrastructure, Api)
│   ├── src/
│   └── tests/
├── frontend/            # React + Vite + TS — pages/components/tests
│   └── src/
│       ├── pages/       # Organizacoes, Parceiros, Projetos, Apontamentos — componentes e testes colocalizados
│       └── shared/      # componentes, serviços de API e tipos compartilhados
└── docker-compose.yml   # PostgreSQL local
```

## Backend

Arquitetura hexagonal (ports & adapters), seguindo SOLID, DDD e TDD:

- `Domain`: entidades, value objects (Cnpj, Cpf, Cep, Telefone) e regras de negócio, sem dependências externas.
- `Application`: casos de uso e portas (interfaces) de entrada/saída.
- `Infrastructure`: adapters de saída (EF Core + PostgreSQL, migrations).
- `Api`: adapter de entrada (controllers HTTP REST).

```bash
cd backend
dotnet restore
dotnet test
dotnet run --project src/ActionOrange.Api
```

Aplicar migrations (requer PostgreSQL rodando via `docker compose up -d`):

```bash
dotnet ef database update --project src/ActionOrange.Infrastructure --startup-project src/ActionOrange.Api
```

## Frontend

```bash
cd frontend
npm install
npm run dev
npm run test
```

Copie `.env.example` para `.env` e ajuste `VITE_API_URL` se necessário.

## Banco de dados

```bash
docker compose up -d
```

Sobe um PostgreSQL 16 em `localhost:5433` (db `action_orange`, user/senha `postgres`). A porta `5433` foi usada no host para não conflitar com outro Postgres local; ajuste `ConnectionStrings:DefaultConnection` em `backend/src/ActionOrange.Api/appsettings.json` se preferir outra porta.
