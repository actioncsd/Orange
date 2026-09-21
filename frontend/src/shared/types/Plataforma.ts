export interface OrganizacaoPlataforma {
  id: string;
  nome: string;
  razaoSocial: string;
  cnpj: string;
  email: string;
  telefone: string;
  cidade: string;
  uf: string;
  ativo: boolean;
  membrosAtivos: number;
  administradoresAtivos: number;
  projetosAtivos: number;
  /** Data (AAAA-MM-DD) do apontamento mais recente: indica se a organização está em uso. */
  ultimoApontamento: string | null;
}

export interface AdministradorOrganizacao {
  nome: string;
  email: string;
  ativo: boolean;
}

export interface OrganizacaoPlataformaDetalhe {
  organizacao: OrganizacaoPlataforma;
  administradores: AdministradorOrganizacao[];
}
