import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { authGuard, canCreateGuard } from './auth.guard';
import { SessionService } from './session.service';

describe('authGuard', () => {
  const run = (load: () => Promise<unknown>) => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: SessionService, useValue: { load } }] });
    return TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/migrations/7' } as RouterStateSnapshot)) as Promise<boolean | UrlTree>;
  };

  it('deixa passar com sessão', async () => {
    expect(await run(() => Promise.resolve({ name: 'x' }))).toBe(true);
  });

  it('sem sessão manda para a entrada guardando o destino', async () => {
    const result = await run(() => Promise.resolve(null));
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/?returnUrl=%2Fmigrations%2F7');
  });

  it('erro de rede também manda para a entrada', async () => {
    const result = await run(() => Promise.reject(new Error('offline')));
    expect(result).toBeInstanceOf(UrlTree);
  });
});

describe('canCreateGuard', () => {
  const run = (roles: string[] | null) => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SessionService, useValue: { load: () => Promise.resolve(roles && { name: 'x', roles }) } }],
    });
    return TestBed.runInInjectionContext(() =>
      canCreateGuard({} as ActivatedRouteSnapshot, { url: '/migrations/new' } as RouterStateSnapshot)) as Promise<boolean | UrlTree>;
  };

  it('operador e gestor acessam o formulário', async () => {
    expect(await run(['operador'])).toBe(true);
    expect(await run(['gestor'])).toBe(true);
  });

  it('leitura volta para a lista', async () => {
    const result = await run(['leitura']);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/migrations');
  });
});
