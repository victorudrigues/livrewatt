import { allowedActions, canCreateRequest } from './permissions';

const names = (statusId: number, roles: Parameters<typeof allowedActions>[1]) =>
  allowedActions(statusId, roles).map(a => a.action);

describe('allowedActions', () => {
  it('leitura não vê ação em nenhum estado', () => {
    for (const status of [1, 2, 3, 4, 5, 6]) expect(names(status, ['leitura'])).toEqual([]);
  });

  it('operador avança o fluxo mas não rejeita nem cancela', () => {
    expect(names(1, ['operador'])).toEqual(['validate']);
    expect(names(2, ['operador'])).toEqual(['sign-contract']);
    expect(names(3, ['operador'])).toEqual(['activate']);
  });

  it('gestor tem as ações do operador e as finais', () => {
    expect(names(1, ['gestor'])).toEqual(['validate', 'reject', 'cancel']);
    expect(names(2, ['gestor'])).toEqual(['sign-contract', 'reject', 'cancel']);
    expect(names(3, ['gestor'])).toEqual(['activate', 'cancel']);
  });

  it('estados finais não têm ação para ninguém', () => {
    for (const status of [4, 5, 6]) expect(names(status, ['gestor', 'operador'])).toEqual([]);
  });

  it('rejeitar e cancelar exigem motivo', () => {
    const byAction = Object.fromEntries(allowedActions(1, ['gestor']).map(a => [a.action, a.needsReason]));
    expect(byAction).toEqual({ validate: false, reject: true, cancel: true });
  });

  it('só operador e gestor criam pedidos', () => {
    expect(canCreateRequest(['leitura'])).toBe(false);
    expect(canCreateRequest(['operador'])).toBe(true);
    expect(canCreateRequest(['gestor'])).toBe(true);
    expect(canCreateRequest([])).toBe(false);
  });
});
