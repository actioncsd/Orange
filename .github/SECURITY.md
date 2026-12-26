# Política de Segurança

## Escopo

Este repositório contém o Action Orange (frontend React e API .NET), ainda em desenvolvimento.
O frontend é publicado provisoriamente em https://actioncsd.github.io/Orange/ via
GitHub Actions + GitHub Pages. Não há dados de clientes reais neste ambiente.

## Quem pode alterar o código

- Somente colaboradores autorizados da organização `actioncsd` têm permissão de escrita.
- A branch `main` é protegida por ruleset, sem exceção para administradores:
  - push direto, force push e exclusão são bloqueados;
  - toda mudança entra por Pull Request com ao menos 1 aprovação de outra pessoa;
  - aprovações são descartadas quando entra um commit novo;
  - o CI (lint, testes e build do frontend) precisa passar antes do merge.
- Workflows disparados por Pull Requests de colaboradores externos só rodam após
  aprovação manual de alguém com permissão de escrita.

## GitHub Actions

- O `GITHUB_TOKEN` tem permissão padrão somente de leitura.
- Apenas actions criadas pelo GitHub (`actions/*`) podem ser executadas.
- O deploy só é disparado por push na `main` ou manualmente (`workflow_dispatch`);
  nenhum workflow roda com `pull_request_target`.
- Nunca adicione segredos (tokens, senhas, chaves, connection strings) ao código,
  aos workflows ou a variáveis `VITE_*`: tudo que entra no build do frontend é público.

## Reportando uma vulnerabilidade

Não abra uma issue pública. Use o formulário privado em
**Security → Report a vulnerability** neste repositório.

Responderemos assim que possível e manteremos o reporte confidencial até a correção.
