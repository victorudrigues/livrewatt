import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { canCreateRequest } from './permissions';
import { SessionService } from './session.service';

// Só decide o que mostrar. Quem protege os dados é o gateway, que recusa a chamada sem sessão.
export const authGuard: CanActivateFn = async (_route, state) => {
  const session = inject(SessionService);
  const router = inject(Router);

  const user = await session.load().catch(() => null);
  return user ? true : router.createUrlTree(['/'], { queryParams: { returnUrl: state.url } });
};

// Formulário de novo pedido: quem não pode criar volta para a lista em vez de preencher
// um formulário que o servidor vai recusar com 403.
export const canCreateGuard: CanActivateFn = async () => {
  const session = inject(SessionService);
  const router = inject(Router);

  const user = await session.load().catch(() => null);
  return user && canCreateRequest(user.roles) ? true : router.createUrlTree(['/migrations']);
};
