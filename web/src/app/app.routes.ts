import { Routes } from '@angular/router';
import { authGuard, canCreateGuard } from './core/auth.guard';
import { EntryPage } from './pages/entry.page';
import { ShellComponent } from './pages/shell.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', component: EntryPage, title: 'LivreWatt' },
  {
    path: 'migrations',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', loadComponent: () => import('./pages/migration-list.page').then(m => m.MigrationListPage), title: 'Pedidos de migração · LivreWatt' },
      { path: 'new', canActivate: [canCreateGuard], loadComponent: () => import('./pages/new-migration.page').then(m => m.NewMigrationPage), title: 'Novo pedido · LivreWatt' },
      { path: ':id', loadComponent: () => import('./pages/migration-detail.page').then(m => m.MigrationDetailPage), title: 'Pedido · LivreWatt' },
    ],
  },
  { path: '**', redirectTo: '' },
];
