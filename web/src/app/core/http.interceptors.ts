import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { SessionService } from './session.service';

const sameOriginApi = (url: string) => url.startsWith('/api/') || url.startsWith('/bff/');

// O gateway recusa chamadas sem este cabeçalho. Um formulário de outro site não consegue
// enviá-lo sem disparar o preflight de CORS, então ele funciona como defesa contra CSRF.
export const csrfInterceptor: HttpInterceptorFn = (req, next) =>
  next(sameOriginApi(req.url) ? req.clone({ setHeaders: { 'X-CSRF': '1' } }) : req);

// 401 na API significa sessão expirada no gateway: volta ao login sem perder a tela atual.
export const sessionExpiredInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(SessionService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401 && req.url.startsWith('/api/')) {
        session.login(router.url);
      }
      return throwError(() => error);
    }),
  );
};
