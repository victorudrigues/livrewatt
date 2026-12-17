import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { csrfInterceptor, sessionExpiredInterceptor } from './http.interceptors';
import { SessionService } from './session.service';

describe('interceptors', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  const login = vi.fn();

  beforeEach(() => {
    login.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([csrfInterceptor, sessionExpiredInterceptor])),
        provideHttpClientTesting(),
        { provide: SessionService, useValue: { login } },
        { provide: Router, useValue: { url: '/migrations/42' } },
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('envia X-CSRF para a API e para o BFF', () => {
    http.get('/api/onboarding/migrations').subscribe();
    http.get('/bff/user').subscribe();
    expect(backend.expectOne('/api/onboarding/migrations').request.headers.get('X-CSRF')).toBe('1');
    expect(backend.expectOne('/bff/user').request.headers.get('X-CSRF')).toBe('1');
  });

  it('não envia o cabeçalho para outra origem', () => {
    http.get('https://example.org/data').subscribe();
    expect(backend.expectOne('https://example.org/data').request.headers.has('X-CSRF')).toBe(false);
  });

  it('401 na API leva ao login preservando a tela atual', () => {
    http.get('/api/onboarding/migrations').subscribe({ error: () => undefined });
    backend.expectOne('/api/onboarding/migrations').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(login).toHaveBeenCalledWith('/migrations/42');
  });

  it('403 não derruba a sessão', () => {
    http.post('/api/onboarding/migrations/1/cancel', {}).subscribe({ error: () => undefined });
    backend.expectOne('/api/onboarding/migrations/1/cancel').flush(null, { status: 403, statusText: 'Forbidden' });
    expect(login).not.toHaveBeenCalled();
  });
});
