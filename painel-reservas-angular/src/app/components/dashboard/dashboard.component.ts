import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { ReservaService } from '../../services/reserva.service';
import { SignalRService } from '../../services/signalr.service';
import { Reserva, QuantidadeTotalResponse } from '../../models/reserva.model';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.scss']
})
export class DashboardComponent implements OnInit, OnDestroy {
  private destroy$ = new Subject<void>();

  reservas: Reserva[] = [];
  quantidades: QuantidadeTotalResponse | null = null;

  filtros = {
    tipoExperiencia: 'todos',
    tipo: 'todos',
    pesquisa: '',
    data: new Date().toISOString().split('T')[0],
    page: 1
  };

  totalPaginas = 1;
  totalReservas = 0;
  reservasAtivas = 0;
  reservasFinalizadas = 0;
  totalPessoas = 0;

  carregando = false;
  mensagem = '';
  tipoMensagem: 'sucesso' | 'erro' | 'aviso' = 'sucesso';

  constructor(
    private reservaService: ReservaService,
    private signalRService: SignalRService
  ) {}

  ngOnInit(): void {
    this.carregarReservas();
    this.carregarQuantidades();
    this.iniciarSignalR();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    this.signalRService.stopConnection();
  }

  private iniciarSignalR(): void {
    this.signalRService.startConnection().then(() => {
      console.log('SignalR conectado');
    }).catch(err => console.error('Erro ao conectar SignalR:', err));

    this.signalRService.reservaAtualizada$
      .pipe(takeUntil(this.destroy$))
      .subscribe(() => {
        this.carregarReservas();
        this.carregarQuantidades();
      });
  }

  carregarReservas(): void {
    this.carregando = true;
    this.reservaService.getReservas(this.filtros)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => {
          this.reservas = data.reservas || data;
          this.totalPaginas = data.totalPaginas || 1;
          this.totalReservas = data.totalReservas || this.reservas.length;
          this.reservasAtivas = data.reservasAtivas || 0;
          this.reservasFinalizadas = data.reservasFinalizadas || 0;
          this.totalPessoas = (data.totalAdultos || 0) + (data.totalCriancas || 0) + (data.totalBebes || 0);
          this.carregando = false;
        },
        error: (err) => {
          console.error('Erro ao carregar reservas:', err);
          this.carregando = false;
          this.mostrarMensagem('Erro ao carregar reservas.', 'erro');
        }
      });
  }

  carregarQuantidades(): void {
    this.reservaService.getQuantidadeTotal(this.filtros.data)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => {
          this.quantidades = data;
        },
        error: (err) => console.error('Erro ao carregar quantidades:', err)
      });
  }

  aplicarFiltros(): void {
    this.filtros.page = 1;
    this.carregarReservas();
    this.carregarQuantidades();
  }

  limparFiltros(): void {
    this.filtros = {
      tipoExperiencia: 'todos',
      tipo: 'todos',
      pesquisa: '',
      data: new Date().toISOString().split('T')[0],
      page: 1
    };
    this.carregarReservas();
    this.carregarQuantidades();
  }

  mudarPagina(pagina: number): void {
    if (pagina >= 1 && pagina <= this.totalPaginas) {
      this.filtros.page = pagina;
      this.carregarReservas();
    }
  }

  encerrarReserva(id: number): void {
    if (!confirm('Tem certeza que deseja encerrar esta reserva?')) return;

    this.reservaService.encerrarReserva(id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          this.mostrarMensagem(res.message || 'Reserva encerrada com sucesso!', 'sucesso');
          this.carregarReservas();
          this.carregarQuantidades();
        },
        error: (err) => {
          this.mostrarMensagem(err.error?.message || 'Erro ao encerrar reserva.', 'erro');
        }
      });
  }

  deletarReserva(id: number): void {
    if (!confirm('Tem certeza que deseja excluir esta reserva? Esta ação não pode ser desfeita.')) return;

    this.reservaService.deletarReserva(id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.mostrarMensagem('Reserva excluída com sucesso!', 'sucesso');
          this.carregarReservas();
          this.carregarQuantidades();
        },
        error: (err) => {
          this.mostrarMensagem(err.error?.message || 'Erro ao excluir reserva.', 'erro');
        }
      });
  }

  exportarExcel(): void {
    const url = this.reservaService.exportarExcel(this.filtros);
    window.open(url, '_blank');
  }

  getStatusClass(status: string): string {
    switch (status?.toLowerCase()) {
      case 'ativo': return 'badge-ativo';
      case 'fila': return 'badge-fila';
      case 'finalizado': return 'badge-finalizado';
      case 'encerrado': return 'badge-encerrado';
      case 'confirmado': return 'badge-confirmado';
      default: return 'badge-default';
    }
  }

  getTotalPessoas(reserva: Reserva): number {
    return (reserva.quantidadeAdultos || 0) + (reserva.quantidadeCriancas || 0) + (reserva.quantidadeBebes || 0);
  }

  private mostrarMensagem(texto: string, tipo: 'sucesso' | 'erro' | 'aviso'): void {
    this.mensagem = texto;
    this.tipoMensagem = tipo;
    setTimeout(() => this.mensagem = '', 5000);
  }

  getPaginas(): number[] {
    return Array.from({ length: this.totalPaginas }, (_, i) => i + 1);
  }
}
