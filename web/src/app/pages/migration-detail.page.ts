import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ActionInfo, allowedActions } from '../core/permissions';
import { SessionService } from '../core/session.service';
import { formatCalendarDate, formatInstant } from '../core/format';
import { describeError, MigrationDetails, MigrationsApi } from '../migrations/migrations.api';
import { StatusBadgeComponent } from '../migrations/status-badge.component';

@Component({
  selector: 'app-migration-detail',
  imports: [RouterLink, StatusBadgeComponent],
  template: `
    <main class="page">
      <a class="back" routerLink="/migrations">Voltar para os pedidos</a>

      @if (loadError()) {
        <div class="notice notice-error" role="alert">{{ loadError() }} <button type="button" class="btn" (click)="load()">Tentar de novo</button></div>
      } @else if (request(); as r) {
        <div class="page-head">
          <div>
            <h1>{{ r.consumerUnitCode }}</h1>
            <p>Pedido de migração para {{ date(r.migrationDate) }}</p>
          </div>
          <app-status-badge [status]="r.status" />
        </div>

        <div class="detail">
          <section class="facts" aria-labelledby="facts-title">
            <h2 id="facts-title" class="visually-hidden">Dados do pedido</h2>
            <dl>
              <dt>Unidade</dt><dd>{{ r.consumerUnitCode }}</dd>
              <dt>Migração em</dt><dd>{{ date(r.migrationDate) }}</dd>
              <dt>Estado</dt><dd>{{ r.status.name }}</dd>
            </dl>

            @if (feedback(); as f) {
              <div class="notice" [class.notice-error]="f.kind === 'error'" [class.notice-ok]="f.kind === 'ok'" role="status">
                {{ f.message }}
                @if (f.conflict) { <button type="button" class="btn" (click)="load()">Recarregar</button> }
              </div>
            }

            @if (actions().length > 0) {
              <div class="actions">
                <h3>Próximo passo</h3>
                @if (pending(); as p) {
                  <div class="reason-box">
                    <label for="reason">Motivo para {{ p.label.toLowerCase() }}</label>
                    <textarea id="reason" [value]="reason()" (input)="reason.set($any($event.target).value)" maxlength="500"></textarea>
                    <div class="row">
                      <button type="button" class="btn btn-danger" [disabled]="busy() || !reason().trim()" (click)="run(p)">Confirmar: {{ p.label.toLowerCase() }}</button>
                      <button type="button" class="btn btn-quiet" (click)="pending.set(null)">Voltar</button>
                    </div>
                  </div>
                } @else {
                  <div class="row">
                    @for (a of actions(); track a.action) {
                      <button type="button" class="btn" [class.btn-primary]="!a.destructive" [class.btn-danger]="a.destructive"
                              [disabled]="busy()" (click)="start(a)">{{ a.label }}</button>
                    }
                  </div>
                }
              </div>
            }
          </section>

          <section aria-labelledby="history-title">
            <h2 id="history-title">Histórico</h2>
            <ol class="timeline">
              @for (change of r.history; track $index; let last = $last) {
                <li [class.current]="last">
                  <div class="what">{{ change.newStatus.name }}</div>
                  <div class="meta">{{ instant(change.occurredAt) }} por {{ change.changedBy.name }}</div>
                  @if (change.reason) { <p class="reason">{{ change.reason }}</p> }
                </li>
              }
            </ol>
          </section>
        </div>
      } @else {
        <p role="status">Carregando pedido…</p>
      }
    </main>
  `,
})
export class MigrationDetailPage implements OnInit {
  private readonly api = inject(MigrationsApi);
  private readonly session = inject(SessionService);

  readonly id = input.required<string>();

  protected readonly request = signal<MigrationDetails | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly pending = signal<ActionInfo | null>(null);
  protected readonly reason = signal('');
  protected readonly feedback = signal<{ kind: 'ok' | 'error'; message: string; conflict: boolean } | null>(null);
  protected readonly actions = computed(() => {
    const r = this.request();
    return r ? allowedActions(r.status.id, this.session.roles()) : [];
  });
  protected readonly date = formatCalendarDate;
  protected readonly instant = formatInstant;

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.feedback.set(null);
    this.api.get(this.id()).subscribe({
      next: r => this.request.set(r),
      error: (e: unknown) => this.loadError.set(describeError(e).message),
    });
  }

  protected start(action: ActionInfo): void {
    this.feedback.set(null);
    if (action.needsReason) {
      this.reason.set('');
      this.pending.set(action);
    } else {
      this.run(action);
    }
  }

  protected run(action: ActionInfo): void {
    this.busy.set(true);
    this.api.transition(this.id(), action.action, action.needsReason ? this.reason().trim() : undefined).subscribe({
      next: () => {
        this.busy.set(false);
        this.pending.set(null);
        this.feedback.set({ kind: 'ok', message: 'Pedido atualizado.', conflict: false });
        this.api.get(this.id()).subscribe(r => this.request.set(r));
      },
      error: (e: unknown) => {
        const { message, conflict } = describeError(e);
        this.busy.set(false);
        this.feedback.set({ kind: 'error', message, conflict });
      },
    });
  }
}
