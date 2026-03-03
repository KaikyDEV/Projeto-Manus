import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  {
    path: 'dashboard',
    loadComponent: () => import('./components/dashboard/dashboard.component').then(m => m.DashboardComponent)
  },
  {
    path: 'nova-reserva',
    loadComponent: () => import('./components/nova-reserva/nova-reserva.component').then(m => m.NovaReservaComponent)
  },
  {
    path: 'editar/:id',
    loadComponent: () => import('./components/editar-reserva/editar-reserva.component').then(m => m.EditarReservaComponent)
  },
  {
    path: 'capacidade',
    loadComponent: () => import('./components/capacidade/capacidade.component').then(m => m.CapacidadeComponent)
  },
  { path: '**', redirectTo: 'dashboard' }
];
