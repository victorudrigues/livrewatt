import { Component, ElementRef, OnInit, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { SessionService, safeReturnUrl } from '../core/session.service';

// Duração do deslize até a tela ficar só com o fundo âmbar. O tema do Keycloak começa nesse
// mesmo quadro, então a ida para a página de acesso parece continuação da animação.
const TRANSITION_MS = 850;

@Component({
  selector: 'app-entry',
  host: { '[class.closing]': 'closing()', '(document:keydown.enter)': 'onEnterKey($event)' },
  template: `
    <div class="entry">
      @for (step of steps; track step.name) {
        <div class="entry-band" aria-hidden="true">
          <span class="entry-wire"></span>
          <svg class="entry-switch" viewBox="0 0 90 60">
            <rect class="gap" x="8" y="20" width="74" height="20" />
            <circle cx="14" cy="30" r="6" /><circle cx="76" cy="30" r="6" />
            <line class="blade" x1="14" y1="30" x2="72" y2="30" />
          </svg>
          <p class="entry-step"><b>{{ step.name }}</b><small>{{ step.detail }}</small></p>
        </div>
      }

      <main class="entry-goal">
        <span class="entry-lead" aria-hidden="true"></span>
        <svg class="entry-switch" viewBox="0 0 90 60" aria-hidden="true">
          <rect class="gap" x="8" y="20" width="74" height="20" />
          <circle cx="14" cy="30" r="6" /><circle cx="76" cy="30" r="6" />
          <line class="blade" x1="14" y1="30" x2="72" y2="30" />
        </svg>
        <span class="entry-feed" aria-hidden="true"></span>

        <section class="entry-copy" #copy aria-labelledby="entry-title">
          <h1 id="entry-title" class="wordmark">LivreWatt</h1>
          <p class="lede">Acompanhe cada unidade consumidora do pedido de migração até a ativação no mercado livre.</p>
          @if (failed()) {
            <div class="notice notice-error" role="alert">Não foi possível falar com o servidor. Tente entrar de novo.</div>
          } @else if (accessFailed) {
            <div class="notice notice-error" role="alert">O acesso não foi concluído. Entre de novo.</div>
          }
          <button #enterButton type="button" class="entry-enter" (click)="enter()" [disabled]="checking() || closing()">
            {{ checking() ? 'Verificando sua sessão…' : 'Entrar' }}
          </button>
          <p class="fineprint">Você vai digitar usuário e senha na página de acesso da empresa. O LivreWatt nunca vê a sua senha.</p>
        </section>

        <p class="entry-step" aria-hidden="true"><b>Ativo</b><small>no mercado livre</small></p>
      </main>
    </div>
  `,
})
export class EntryPage implements OnInit {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly copy = viewChild.required<ElementRef<HTMLElement>>('copy');
  private readonly enterButton = viewChild.required<ElementRef<HTMLButtonElement>>('enterButton');

  protected readonly checking = signal(true);
  protected readonly failed = signal(false);
  protected readonly closing = signal(false);
  // O gateway manda de volta para cá quando o retorno do login é recusado (link vencido ou reaproveitado).
  protected readonly accessFailed = this.route.snapshot.queryParamMap.get('acesso') === 'falhou';

  // Etapas já concluídas no caminho até o mercado livre: cada uma é uma chave fechada.
  protected readonly steps = [
    { name: 'Solicitado', detail: 'pedido registrado' },
    { name: 'Validado', detail: 'pela distribuidora' },
    { name: 'CCV assinado', detail: 'representação na CCEE' },
  ];

  constructor() {
    // O condutor passa na altura do botão em qualquer tela. CSSOM, e não atributo style,
    // para continuar dentro da CSP sem 'unsafe-inline'.
    const align = () => {
      const button = this.enterButton().nativeElement;
      const center = button.getBoundingClientRect().top + button.offsetHeight / 2;
      this.host.nativeElement.style.setProperty('--wire-y', `${Math.round(center)}px`);
    };
    afterNextRender(() => {
      align();
      new ResizeObserver(align).observe(this.copy().nativeElement);
      window.addEventListener('resize', align, { passive: true });
    });
  }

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

  protected onEnterKey(event: Event): void {
    // O Enter no próprio botão já dispara o clique; aqui só o atalho de fora dele.
    if (event.target === this.enterButton().nativeElement) return;
    this.enter();
  }

  protected enter(): void {
    if (this.checking() || this.closing()) return;
    this.closing.set(true);
    const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    setTimeout(() => this.session.login(this.returnUrl()), reduced ? 0 : TRANSITION_MS);
  }
}
