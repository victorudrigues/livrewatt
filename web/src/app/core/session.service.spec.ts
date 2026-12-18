import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { safeReturnUrl, SessionService } from './session.service';

describe('SessionService', () => {
  let service: SessionService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(SessionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('guarda o usuário e consulta o gateway uma vez só', async () => {
    const first = service.load();
    const second = service.load();
    http.expectOne('/bff/user').flush({ name: 'Usuario Gestor', username: 'gestor', roles: ['gestor'], logoutUrl: '/bff/logout?sid=x' });

    expect(await first).toEqual(await second);
    expect(service.roles()).toEqual(['gestor']);
  });

  it('401 significa sem sessão, não erro', async () => {
    const result = service.load();
    http.expectOne('/bff/user').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(await result).toBeNull();
    expect(service.user()).toBeNull();
  });

  it('falha do servidor propaga e permite tentar de novo', async () => {
    const result = service.load();
    http.expectOne('/bff/user').flush(null, { status: 502, statusText: 'Bad Gateway' });
    await expect(result).rejects.toBeTruthy();

    const retry = service.load();
    http.expectOne('/bff/user').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(await retry).toBeNull();
  });
});

describe('safeReturnUrl', () => {
  it('aceita só caminhos locais', () => {
    expect(safeReturnUrl('/migrations/1')).toBe('/migrations/1');
    expect(safeReturnUrl('https://evil.example')).toBe('/migrations');
    expect(safeReturnUrl('//evil.example')).toBe('/migrations');
    expect(safeReturnUrl('/\\evil.example')).toBe('/migrations');
  });
});
