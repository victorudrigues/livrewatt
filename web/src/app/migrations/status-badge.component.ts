import { Component, computed, input } from '@angular/core';
import { StatusView } from './migrations.api';

// Estados 1 a 4 avançam pelo fluxo; 5 e 6 são finais negativos e não ocupam posição na trilha.
@Component({
  selector: 'app-status-badge',
  template: `
    <span class="status" [class.status-active]="status().id === 4" [class.status-closed]="closed()">
      <span class="status-track" aria-hidden="true">
        @for (step of steps; track step) {
          <i [class.on]="!closed() && step <= status().id"></i>
        }
      </span>
      {{ status().name }}
    </span>
  `,
})
export class StatusBadgeComponent {
  readonly status = input.required<StatusView>();
  protected readonly steps = [1, 2, 3, 4];
  protected readonly closed = computed(() => this.status().id >= 5);
}
