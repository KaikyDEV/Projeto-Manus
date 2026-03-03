export type ReservaStatus = 'Ativo' | 'Fila' | 'Finalizado' | 'Encerrado' | 'Confirmado';

export interface Reserva {
  id: number;
  data: string;
  horarioChegada: string;
  tipo: string;
  quantidadeAdultos: number;
  quantidadeCriancas: number;
  quantidadeBebes: number;
  nome: string;
  telefone: string;
  status: ReservaStatus;
  tipoExperiencia: string;
  calcao: number;
  email: string;
  observacao: string;
  dataCriacao: string;
}

export interface ReservaFormFilter {
  tipoExperiencia?: string;
  tipo?: string;
  pesquisa?: string;
  data?: string;
  page?: number;
}

export interface ReservaFormStats {
  totalReservas: number;
  reservasAtivas: number;
  reservasFinalizadas: number;
  totalAdultos: number;
  totalCriancas: number;
  totalBebes: number;
  totalPaginas: number;
  paginaAtual: number;
}

export interface QuantidadeTotalResponse {
  sucesso: boolean;
  data: string;
  resultado: {
    cafe: number;
    cafeFila: number;
    almocoBuffet: number;
    almocoBuffetFila: number;
    almocoDeck: number;
    almocoDeckFila: number;
  };
}
