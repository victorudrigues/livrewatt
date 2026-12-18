import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { MigrationAction } from '../core/permissions';

export interface StatusView { id: number; name: string; }
export interface Actor { id: string; name: string; }

export interface MigrationSummary {
  id: string;
  consumerUnitCode: string;
  migrationDate: string;
  status: StatusView;
  updatedAt: string;
}

export interface StatusChange {
  previousStatus: StatusView | null;
  newStatus: StatusView;
  occurredAt: string;
  reason: string | null;
  changedBy: Actor;
}

export interface MigrationDetails {
  id: string;
  consumerUnitCode: string;
  migrationDate: string;
  status: StatusView;
  history: StatusChange[];
}

const BASE = '/api/onboarding/migrations';

@Injectable({ providedIn: 'root' })
export class MigrationsApi {
  private readonly http = inject(HttpClient);

  list(status?: number): Observable<MigrationSummary[]> {
    const params = status ? new HttpParams().set('status', status) : undefined;
    return this.http.get<MigrationSummary[]>(BASE, { params });
  }

  get(id: string): Observable<MigrationDetails> {
    return this.http.get<MigrationDetails>(`${BASE}/${encodeURIComponent(id)}`);
  }

  create(consumerUnitCode: string, migrationDate: string): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(BASE, { consumerUnitCode, migrationDate });
  }

  transition(id: string, action: MigrationAction, reason?: string): Observable<void> {
    return this.http.post<void>(`${BASE}/${encodeURIComponent(id)}/${action}`, reason === undefined ? {} : { reason });
  }
}

// Traduz a resposta de erro em texto para a tela. Os 400/404/409 do Onboarding chegam
// como ProblemDetails; o detail já é escrito para o usuário.
export function describeError(error: unknown): { message: string; conflict: boolean } {
  if (!(error instanceof HttpErrorResponse)) return { message: 'Algo deu errado. Tente de novo.', conflict: false };

  if (error.status === 0) return { message: 'Sem conexão com o servidor. Verifique a rede e tente de novo.', conflict: false };
  if (error.status === 403) return { message: 'Seu perfil não permite esta ação.', conflict: false };
  if (error.status === 409) {
    return { message: 'Outra pessoa alterou este pedido enquanto você o via. Recarregue para ver a versão atual.', conflict: true };
  }

  const detail = typeof error.error === 'object' && error.error ? (error.error.detail ?? error.error.title) : null;
  if (typeof detail === 'string' && detail.length > 0) return { message: detail, conflict: false };
  if (error.status === 404) return { message: 'Pedido não encontrado.', conflict: false };
  return { message: 'O servidor não conseguiu concluir a operação. Tente de novo.', conflict: false };
}
