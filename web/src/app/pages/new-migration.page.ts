import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { addDays, formatCalendarDate } from '../core/format';
import { describeError, MigrationsApi } from '../migrations/migrations.api';

// Mesma antecedência que o domínio exige; aqui só orienta o preenchimento.
const NOTICE_DAYS = 90;

@Component({
  selector: 'app-new-migration',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <main class="page">
      <a class="back" routerLink="/migrations">Voltar para os pedidos</a>
      <h1>Novo pedido de migração</h1>

      <form class="form-panel" [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="field">
          <label for="unit">Unidade consumidora</label>
          <input id="unit" formControlName="consumerUnitCode" autocomplete="off" aria-describedby="unit-hint" />
          <span id="unit-hint" class="hint">Código da unidade na distribuidora.</span>
        </div>
        <div class="field">
          <label for="date">Data de migração</label>
          <input id="date" type="date" formControlName="migrationDate" [min]="earliest" aria-describedby="date-hint" />
          <span id="date-hint" class="hint">A migração exige {{ noticeDays }} dias de antecedência: a primeira data possível é {{ earliestLabel }}.</span>
        </div>

        @if (submitted() && form.invalid) {
          <div class="notice notice-error" role="alert">Preencha a unidade consumidora e a data de migração.</div>
        }
        @if (error()) {
          <div class="notice notice-error" role="alert">{{ error() }}</div>
        }

        <div class="form-actions">
          <button type="submit" class="btn btn-primary" [disabled]="saving()">Registrar pedido</button>
          <a class="btn btn-quiet" routerLink="/migrations">Cancelar</a>
        </div>
      </form>
    </main>
  `,
})
export class NewMigrationPage {
  private readonly api = inject(MigrationsApi);
  private readonly router = inject(Router);

  protected readonly noticeDays = NOTICE_DAYS;
  protected readonly earliest = addDays(new Date(), NOTICE_DAYS);
  protected readonly earliestLabel = formatCalendarDate(this.earliest);
  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = new FormGroup({
    consumerUnitCode: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50)] }),
    migrationDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  protected submit(): void {
    this.submitted.set(true);
    this.error.set(null);
    if (this.form.invalid) return;

    const { consumerUnitCode, migrationDate } = this.form.getRawValue();
    this.saving.set(true);
    this.api.create(consumerUnitCode.trim(), migrationDate).subscribe({
      next: ({ id }) => void this.router.navigate(['/migrations', id]),
      error: (e: unknown) => { this.error.set(describeError(e).message); this.saving.set(false); },
    });
  }
}
