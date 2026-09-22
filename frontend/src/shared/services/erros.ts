/**
 * O login foi aceito pela API, mas o navegador não guardou o cookie de sessão. Acontece quando o frontend e a API
 * estão em sites diferentes e o navegador bloqueia cookies de outro site.
 */
export class SessaoNaoGuardadaError extends Error {
  constructor() {
    super('O navegador não guardou o cookie de sessão.');
    this.name = 'SessaoNaoGuardadaError';
  }
}
