import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ReservaService } from '../../services/reserva.service';

@Component({
  selector: 'app-capacidade',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './capacidade.component.html',
  styleUrls: ['./capacidade.component.scss']
})
export class CapacidadeComponent {
  ajuste = {
    tipo: '',
    tipoExperiencia: '',
    data: new Date().toISOString().split('T')[0],
    limiteExtra: 0
  };

  bloqueio = {
    data: new Date().toISOString().split('T')[0],
    tipoExperiencia: ''
  };

  mensagem = '';
  tipoMensagem: 'sucesso' | 'erro' | 'aviso' = 'sucesso';
  carregando = false;

  tiposExperiencia: { [key: string]: string[] } = {
    cafe: ['Sistema de Buffet Livre'],
    almoco: ['Buffet Livre Fogão à Lenha'],
    deck: ['A Lá Carte Espaço Deck da Villa']
  };

  experienciasDisponiveis: string[] = [];
  todasExperiencias = [
    'Sistema de Buffet Livre',
    'Buffet Livre Fogão à Lenha',
    'A Lá Carte Espaço Deck da Villa'
  ];

  constructor(private reservaService: ReservaService) {}

  onTipoChange(): void {
    const tipo = this.ajuste.tipo?.toLowerCase() || '';
    this.experienciasDisponiveis = this.tiposExperiencia[tipo] || [];
    this.ajuste.tipoExperiencia = this.experienciasDisponiveis[0] || '';
  }

  salvarAjuste(): void {
    if (!this.ajuste.tipo || !this.ajuste.data) {
      this.mostrarMensagem('Preencha todos os campos.', 'erro');
      return;
    }

    this.carregando = true;
    this.reservaService.aumentarCapacidade(this.ajuste)
      .subscribe({
        next: (res) => {
          this.carregando = false;
          this.mostrarMensagem(res.message || 'Capacidade ajustada com sucesso!', 'sucesso');
        },
        error: (err) => {
          this.carregando = false;
          this.mostrarMensagem(err.error?.message || 'Erro ao ajustar capacidade.', 'erro');
        }
      });
  }

  bloquearData(): void {
    if (!this.bloqueio.data || !this.bloqueio.tipoExperiencia) {
      this.mostrarMensagem('Preencha a data e o tipo de experiência.', 'erro');
      return;
    }

    this.carregando = true;
    this.reservaService.bloquearData(this.bloqueio.data, this.bloqueio.tipoExperiencia)
      .subscribe({
        next: (res) => {
          this.carregando = false;
          this.mostrarMensagem(res.message || 'Data bloqueada com sucesso!', 'sucesso');
        },
        error: (err) => {
          this.carregando = false;
          this.mostrarMensagem(err.error?.message || 'Erro ao bloquear data.', 'erro');
        }
      });
  }

  private mostrarMensagem(texto: string, tipo: 'sucesso' | 'erro' | 'aviso'): void {
    this.mensagem = texto;
    this.tipoMensagem = tipo;
    setTimeout(() => this.mensagem = '', 6000);
  }
}
