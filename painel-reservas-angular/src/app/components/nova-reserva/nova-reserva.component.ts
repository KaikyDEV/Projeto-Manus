import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ReservaService } from '../../services/reserva.service';
import { Reserva } from '../../models/reserva.model';

@Component({
  selector: 'app-nova-reserva',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './nova-reserva.component.html',
  styleUrls: ['./nova-reserva.component.scss']
})
export class NovaReservaComponent implements OnInit {
  reserva: Partial<Reserva> = {
    quantidadeAdultos: 1,
    quantidadeCriancas: 0,
    quantidadeBebes: 0,
    calcao: 0,
    observacao: '',
    email: ''
  };

  carregando = false;
  mensagem = '';
  tipoMensagem: 'sucesso' | 'erro' | 'aviso' = 'sucesso';

  tiposExperiencia: { [key: string]: string[] } = {
    cafe: ['Sistema de Buffet Livre'],
    almoco: ['Buffet Livre Fogão à Lenha'],
    deck: ['A Lá Carte Espaço Deck da Villa'],
    'cafe e almoco': ['Sistema de Buffet Livre', 'Buffet Livre Fogão à Lenha']
  };

  experienciasDisponiveis: string[] = [];

  constructor(
    private reservaService: ReservaService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.reserva.data = new Date().toISOString().split('T')[0];
  }

  onTipoChange(): void {
    const tipo = this.reserva.tipo?.toLowerCase() || '';
    this.experienciasDisponiveis = this.tiposExperiencia[tipo] || [];
    this.reserva.tipoExperiencia = this.experienciasDisponiveis[0] || '';
  }

  salvar(): void {
    if (!this.reserva.nome || !this.reserva.tipo || !this.reserva.data || !this.reserva.horarioChegada) {
      this.mostrarMensagem('Preencha todos os campos obrigatórios.', 'erro');
      return;
    }

    this.carregando = true;

    this.reservaService.criarReserva(this.reserva)
      .subscribe({
        next: (res) => {
          this.carregando = false;
          const status = res.message?.toLowerCase().includes('fila') ? 'aviso' : 'sucesso';
          this.mostrarMensagem(res.message || 'Reserva criada com sucesso!', status);
          setTimeout(() => this.router.navigate(['/dashboard']), 2000);
        },
        error: (err) => {
          this.carregando = false;
          this.mostrarMensagem(err.error?.message || 'Erro ao criar reserva.', 'erro');
        }
      });
  }

  cancelar(): void {
    this.router.navigate(['/dashboard']);
  }

  private mostrarMensagem(texto: string, tipo: 'sucesso' | 'erro' | 'aviso'): void {
    this.mensagem = texto;
    this.tipoMensagem = tipo;
    setTimeout(() => this.mensagem = '', 6000);
  }
}
