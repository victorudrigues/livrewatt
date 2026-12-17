import { Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { SessionService } from '../core/session.service';

const ROLE_LABEL: Record<string, string> = { leitura: 'Leitura', operador: 'Operador', gestor: 'Gestor' };

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink],
  template: `
    <header class="topbar">
      <a class="brand" routerLink="/migrations">LivreWatt</a>
      @if (session.user(); as user) {
        <div class="who">
          <span><strong>{{ user.name }}</strong></span>
          @for (role of user.roles; track role) {
            <span class="role-tag">{{ roleLabel(role) }}</span>
          }
          <button type="button" class="btn" (click)="session.logout()">Sair</button>
        </div>
      }
    </header>
    <router-outlet />
  `,
})
export class ShellComponent {
  protected readonly session = inject(SessionService);
  protected roleLabel(role: string): string {
    return ROLE_LABEL[role] ?? role;
  }
}
