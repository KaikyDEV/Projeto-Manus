import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Reserva, QuantidadeTotalResponse } from '../models/reserva.model';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class ReservaService {
  private apiUrl = `${environment.apiUrl}/api/reservaapi`;

  constructor(private http: HttpClient) {}

  getReservas(filters?: {
    tipoExperiencia?: string;
    tipo?: string;
    pesquisa?: string;
    data?: string;
    page?: number;
  }): Observable<any> {
    let params = new HttpParams();
    if (filters?.tipoExperiencia) params = params.set('tipoExperiencia', filters.tipoExperiencia);
    if (filters?.tipo) params = params.set('tipo', filters.tipo);
    if (filters?.pesquisa) params = params.set('pesquisa', filters.pesquisa);
    if (filters?.data) params = params.set('data', filters.data);
    if (filters?.page) params = params.set('page', filters.page.toString());
    return this.http.get<any>(`${environment.apiUrl}/api/reservas`, { params });
  }

  criarReserva(reserva: Partial<Reserva>): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/create`, reserva);
  }

  editarReservaParcial(model: Partial<Reserva> & { nome: string }): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/editar-parcial`, model);
  }

  encerrarReserva(id: number): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/encerrar`, { id });
  }

  bloquearData(data: string, tipoExperiencia: string): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/bloquear-data`, { data, tipoExperiencia });
  }

  getQuantidadeTotal(data?: string, tipos?: { cafe?: boolean; almocoBuffet?: boolean; almocoDeck?: boolean }): Observable<QuantidadeTotalResponse> {
    return this.http.post<QuantidadeTotalResponse>(`${this.apiUrl}/quantidade-total`, { data, tipos });
  }

  aumentarCapacidade(ajuste: { tipo: string; tipoExperiencia: string; data: string; limiteExtra: number }): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/aumentar-capacidade`, ajuste);
  }

  deletarReserva(id: number): Observable<any> {
    return this.http.post<any>(`${environment.apiUrl}/Reserva/Delete/${id}`, {});
  }

  exportarExcel(filters?: { tipo?: string; tipoExperiencia?: string; pesquisa?: string; data?: string }): string {
    let params = new URLSearchParams();
    if (filters?.tipo) params.set('tipo', filters.tipo);
    if (filters?.tipoExperiencia) params.set('tipoExperiencia', filters.tipoExperiencia);
    if (filters?.pesquisa) params.set('pesquisa', filters.pesquisa);
    if (filters?.data) params.set('data', filters.data);
    return `${environment.apiUrl}/Reserva/ExportarExcel?${params.toString()}`;
  }
}
