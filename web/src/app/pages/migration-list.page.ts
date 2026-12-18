import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { canCreateRequest, STATUSES } from '../core/permissions';
import { SessionService } from '../core/session.service';
import { formatCalendarDate, formatInstant } from '../core/format';
import { describeError, MigrationsApi, MigrationSummary } from '../migrations/migrations.api';
import { StatusBadgeComponent } from '../migrations/status-badge.component';

@Component({
  selector: 'app-migration-list',
  imports: [RouterLink, StatusBadgeComponent],
  template: `
    <main class="page">
      <div class="page-head">
        <div>
          <h1>Pedidos de migração</h1>
          <p>Os pedidos alterados por último aparecem primeiro.</p>
        </div>
        @if (canCreate()) {
          <a class="btn btn-primary" routerLink="/migrations/new">Novo pedido</a>
        }
      </div>

      <div class="filters">
        <div class="field">
          <label for="status-filter">Estado</label>
          <select id="status-filter" [value]="status()" (change)="filter($any($event.target).value)">
            <option value="">Todos</option>
            @for (s of statuses; track s.id) {
              <option [value]="s.id">{{ s.name }}</option>
            }
          </select>
        </div>
      </div>

      @if (error()) {
        <div class="notice notice-error" role="alert">{{ error() }} <button type="button" class="btn" (click)="load()">Tentar de novo</button></div>
      } @else if (loading()) {
        <p role="status">Carregando pedidos…</p>
      } @else if (items().length === 0) {
        <div class="empty">
          <p>{{ status() ? 'Nenhum pedido neste estado.' : 'Nenhum pedido de migração ainda.' }}</p>
          @if (canCreate() && !status()) {
            <a class="btn" routerLink="/migrations/new">Registrar o primeiro pedido</a>
          }
        </div>
      } @else {
        <table class="grid">
          <caption class="visually-hidden">Pedidos de migração</caption>
          <thead>
            <tr><th scope="col">Unidade consumidora</th><th scope="col">Migração em</th><th scope="col">Estado</th><th scope="col">Última mudança</th></tr>
          </thead>
          <tbody>
            @for (item of items(); track item.id) {
              <tr>
                <td><a [routerLink]="['/migrations', item.id]">{{ item.consumerUnitCode }}</a></td>
                <td>{{ date(item.migrationDate) }}</td>
                <td><app-status-badge [status]="item.status" /></td>
                <td>{{ instant(item.updatedAt) }}</td>
              </tr>
            }
          </tbody>
        </table>
      }
    </main>
  `,
})
export class MigrationListPage implements OnInit {
  private readonly api = inject(MigrationsApi);
  private readonly session = inject(SessionService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly statuses = STATUSES;
  protected readonly items = signal<MigrationSummary[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly status = signal('');
  protected readonly canCreate = computed(() => canCreateRequest(this.session.roles()));
  protected readonly date = formatCalendarDate;
  protected readonly instant = formatInstant;

  ngOnInit(): void {
    this.status.set(this.route.snapshot.queryParamMap.get('status') ?? '');
    this.load();
  }

  // O filtro fica na URL para o link poder ser compartilhado e o "voltar" do navegador funcionar.
  protected filter(value: string): void {
    this.status.set(value);
    void this.router.navigate([], { queryParams: { status: value || null }, replaceUrl: true });
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.list(this.status() ? Number(this.status()) : undefined).subscribe({
      next: items => { this.items.set(items); this.loading.set(false); },
      error: (e: unknown) => { this.error.set(describeError(e).message); this.loading.set(false); },
    });
  }
}
