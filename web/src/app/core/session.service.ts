import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export type Role = 'leitura' | 'operador' | 'gestor';

export interface SessionUser {
  name: string;
  username: string;
  roles: Role[];
  logoutUrl: string;
}

// A sessão vive no gateway (cookie HttpOnly). O navegador só pergunta quem está logado;
// nenhum token passa por aqui.
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private pending?: Promise<SessionUser | null>;

  readonly user = signal<SessionUser | null>(null);
  readonly roles = computed(() => this.user()?.roles ?? []);

  // Uma consulta por carga de página: o guard é chamado a cada navegação.
  load(): Promise<SessionUser | null> {
    this.pending ??= firstValueFrom(this.http.get<SessionUser>('/bff/user'))
      .then(user => {
        this.user.set(user);
        return user;
      })
      .catch((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          this.user.set(null);
          return null;
        }
        this.pending = undefined;
        throw error;
      });

    return this.pending;
  }

  // Navegação de página inteira: o fluxo OIDC passa pelo Keycloak e volta ao gateway.
  login(returnUrl = '/migrations'): void {
    window.location.assign(`/bff/login?returnUrl=${encodeURIComponent(safeReturnUrl(returnUrl))}`);
  }

  logout(): void {
    const url = this.user()?.logoutUrl;
    if (url) window.location.assign(url);
  }
}

// Só caminhos locais: impede usar o returnUrl como redirecionamento aberto.
export function safeReturnUrl(url: string): string {
  return url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/\\') ? url : '/migrations';
}
