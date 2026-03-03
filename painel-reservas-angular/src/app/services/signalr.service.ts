import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class SignalRService {
  private hubConnection: signalR.HubConnection;

  novoAtendimento$ = new Subject<any>();
  reservaAtualizada$ = new Subject<any>();

  constructor() {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}/atendimentoHub`)
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('NovoAtendimento', (data: any) => {
      this.novoAtendimento$.next(data);
    });

    this.hubConnection.on('ReservaAtualizada', (data: any) => {
      this.reservaAtualizada$.next(data);
    });
  }

  startConnection(): Promise<void> {
    return this.hubConnection.start();
  }

  stopConnection(): Promise<void> {
    return this.hubConnection.stop();
  }

  get connectionState(): signalR.HubConnectionState {
    return this.hubConnection.state;
  }
}
