import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { SessionService, safeReturnUrl } from '../core/session.service';

@Component({
  selector: 'app-entry',
  template: `
    <div class="entry">
      <section class="entry-copy" aria-labelledby="entry-title">
        <h1 id="entry-title" class="wordmark">LivreWatt</h1>
        <p class="lede">Acompanhe cada unidade consumidora do pedido de migração até a ativação no mercado livre.</p>

        @if (checking()) {
          <p role="status">Verificando sua sessão…</p>
        } @else {
          @if (failed()) {
            <div class="notice notice-error" role="alert">Não foi possível falar com o servidor. Tente entrar de novo.</div>
          }
          <button type="button" class="btn btn-primary" (click)="enter()">Entrar</button>
          <p class="fineprint">Você vai digitar usuário e senha na página de acesso da empresa. O LivreWatt nunca vê a sua senha.</p>
        }
      </section>

      <div class="entry-diagram">
        <svg viewBox="0 0 560 360" role="img" aria-labelledby="diagram-title diagram-desc">
          <title id="diagram-title">Caminho da migração</title>
          <desc id="diagram-desc">Diagrama unifilar: a unidade sai da distribuidora, passa pela validação e pela assinatura do CCV e chega ao mercado livre.</desc>
          <path class="unifilar-line" d="M60 70 H500" />
          <path class="unifilar-line energized" d="M60 70 V290 H500" />
          @for (bus of buses; track bus.x) {
            <rect class="unifilar-bus" [class.active]="bus.active" [attr.x]="bus.x - 5" y="250" width="10" height="80" rx="2" />
            <text class="unifilar-label" [attr.x]="bus.x" y="232" text-anchor="middle">{{ bus.label }}</text>
          }
          <circle class="unifilar-bus" cx="60" cy="70" r="9" />
          <text class="unifilar-label" x="80" y="58">Distribuidora</text>
          <text class="unifilar-sub" x="80" y="96">mercado cativo</text>
          <text class="unifilar-sub" x="500" y="350" text-anchor="end">mercado livre</text>
        </svg>
      </div>
    </div>
  `,
})
export class EntryPage implements OnInit {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly checking = signal(true);
  protected readonly failed = signal(false);
  protected readonly buses = [
    { x: 140, label: 'Solicitado', active: false },
    { x: 260, label: 'Validado', active: false },
    { x: 380, label: 'CCV', active: false },
    { x: 490, label: 'Ativo', active: true },
  ];

  private returnUrl(): string {
    return safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl') ?? '/migrations');
  }

  async ngOnInit(): Promise<void> {
    try {
      const user = await this.session.load();
      if (user) {
        await this.router.navigateByUrl(this.returnUrl());
        return;
      }
    } catch {
      this.failed.set(true);
    }
    this.checking.set(false);
  }

  protected enter(): void {
    this.session.login(this.returnUrl());
  }
}
