import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { ReservaService } from '../../services/reserva.service';
import { Reserva } from '../../models/reserva.model';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-editar-reserva',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './editar-reserva.component.html',
  styleUrls: ['./editar-reserva.component.scss']
})
export class EditarReservaComponent implements OnInit {
  reserva: Partial<Reserva> & { id?: number } = {};
  carregando = false;
  carregandoDados = true;
  mensagem = '';
  tipoMensagem: 'sucesso' | 'erro' | 'aviso' = 'sucesso';

  tiposExperiencia: { [key: string]: string[] } = {
    cafe: ['Sistema de Buffet Livre'],
    almoco: ['Buffet Livre Fogão à Lenha'],
    deck: ['A Lá Carte Espaço Deck da Villa'],
    'cafe e almoco': ['Sistema de Buffet Livre', 'Buffet Livre Fogão à Lenha']
  };

  experienciasDisponiveis: string[] = [];

  statusOptions = ['Ativo', 'Fila', 'Finalizado', 'Encerrado', 'Confirmado'];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private http: HttpClient,
    private reservaService: ReservaService
  ) {}

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.carregarReserva(parseInt(id));
    }
  }

  carregarReserva(id: number): void {
    this.http.get<Reserva>(`${environment.apiUrl}/api/reservas/${id}`)
      .subscribe({
        next: (data) => {
          this.reserva = { ...data };
          this.onTipoChange();
          this.carregandoDados = false;
        },
        error: (err) => {
          this.carregandoDados = false;
          this.mostrarMensagem('Erro ao carregar reserva.', 'erro');
        }
      });
  }

  onTipoChange(): void {
    const tipo = this.reserva.tipo?.toLowerCase() || '';
    this.experienciasDisponiveis = this.tiposExperiencia[tipo] || [];
  }

  salvar(): void {
    if (!this.reserva.nome || !this.reserva.tipo || !this.reserva.data) {
      this.mostrarMensagem('Preencha todos os campos obrigatórios.', 'erro');
      return;
    }

    this.carregando = true;

    this.http.post(`${environment.apiUrl}/Reserva/Editar`, this.reserva)
      .subscribe({
        next: (res: any) => {
          this.carregando = false;
          this.mostrarMensagem(res.message || 'Reserva atualizada com sucesso!', 'sucesso');
          setTimeout(() => this.router.navigate(['/dashboard']), 2000);
        },
        error: (err) => {
          this.carregando = false;
          this.mostrarMensagem(err.error?.message || 'Erro ao atualizar reserva.', 'erro');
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
