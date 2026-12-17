// Servidor de testes: implementa o contrato do gateway (BFF + API do Onboarding) em memória
// e serve o build de produção com a mesma CSP estrita que o gateway vai aplicar.
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { appendFileSync, writeFileSync } from 'node:fs';
import { extname, join, normalize } from 'node:path';
import { randomUUID } from 'node:crypto';

const ROOT = new URL('../dist/web/browser/', import.meta.url).pathname;
const PORT = Number(process.env.PORT ?? 5180);

const CSP = [
  "default-src 'self'", "script-src 'self'", "style-src 'self'", "font-src 'self'",
  "img-src 'self' data:", "connect-src 'self'", "frame-ancestors 'none'", "base-uri 'self'", "form-action 'self'",
].join('; ');

const USERS = {
  leitura: { name: 'Usuario Leitura', roles: ['leitura'] },
  operador: { name: 'Usuario Operador', roles: ['operador'] },
  gestor: { name: 'Usuario Gestor', roles: ['gestor'] },
};
const STATUS = { 1: 'Solicitado', 2: 'Validado pela distribuidora', 3: 'CCV assinado', 4: 'Ativo', 5: 'Rejeitado', 6: 'Cancelado' };
const MOVES = { validate: [1, 2], 'sign-contract': [2, 3], activate: [3, 4], reject: [[1, 2], 5], cancel: [[1, 2, 3], 6] };
const NEED = { validate: ['operador', 'gestor'], 'sign-contract': ['operador', 'gestor'], activate: ['operador', 'gestor'], reject: ['gestor'], cancel: ['gestor'] };

const sessions = new Map();
const migrations = new Map();
const status = id => ({ id, name: STATUS[id] });
const system = { id: 'sistema', name: 'sistema' };

function seed(code, date, path) {
  const id = randomUUID();
  const history = [];
  let at = Date.parse('2026-12-10T12:00:00Z');
  let prev = null;
  for (const s of path) {
    history.push({ previousStatus: prev ? status(prev) : null, newStatus: status(s), occurredAt: new Date(at).toISOString(), reason: s >= 5 ? 'Documentação incompleta' : null, changedBy: s === 1 ? system : { id: 'u-op', name: 'Usuario Operador' } });
    prev = s; at += 3_600_000;
  }
  migrations.set(id, { id, consumerUnitCode: code, migrationDate: date, statusId: path.at(-1), history });
}
seed('UC-1001', '2027-05-01', [1]);
seed('UC-1002', '2027-06-15', [1, 2]);
seed('UC-1003', '2027-04-20', [1, 2, 3, 4]);
seed('UC-1004', '2027-07-01', [1, 5]);

const cookie = req => Object.fromEntries((req.headers.cookie ?? '').split(';').filter(Boolean).map(c => c.trim().split('=')));
const json = (res, code, body) => { res.writeHead(code, { 'content-type': 'application/json', 'content-security-policy': CSP }); res.end(body === undefined ? '' : JSON.stringify(body)); };
const problem = (res, code, detail) => json(res, code, { title: 'Erro', status: code, detail });
const body = req => new Promise(r => { let d = ''; req.on('data', c => d += c); req.on('end', () => { try { r(d ? JSON.parse(d) : {}); } catch { r(null); } }); });
const view = m => ({ id: m.id, consumerUnitCode: m.consumerUnitCode, migrationDate: m.migrationDate, status: status(m.statusId) });

// Registro das requisições, conferido pelo E2E (ex.: toda chamada à API levou X-CSRF).
const LOG = new URL('./mock-requests.log', import.meta.url).pathname;
writeFileSync(LOG, '');

async function handle(req, res) {
  const url = new URL(req.url, 'http://localhost');
  const session = sessions.get(cookie(req).mock_session);
  appendFileSync(LOG, `${req.method} ${url.pathname} csrf=${req.headers['x-csrf'] ?? '-'}\n`);

  // Página que faz o papel do Keycloak: escolher o usuário de teste.
  if (url.pathname === '/bff/login') {
    const returnUrl = url.searchParams.get('returnUrl') ?? '/migrations';
    res.writeHead(200, { 'content-type': 'text/html; charset=utf-8', 'content-security-policy': CSP });
    return res.end(`<!doctype html><html lang="pt-BR"><title>Acesso (simulado)</title><h1>Acesso simulado</h1>
      <form method="post" action="/mock/kc"><input type="hidden" name="returnUrl" value="${returnUrl.replace(/"/g, '')}">
      ${Object.keys(USERS).map(u => `<button name="user" value="${u}">Entrar como ${u}</button>`).join(' ')}</form></html>`);
  }
  if (url.pathname === '/mock/kc' && req.method === 'POST') {
    let d = ''; for await (const c of req) d += c;
    const form = new URLSearchParams(d);
    const user = form.get('user');
    if (!USERS[user]) return problem(res, 400, 'usuário inválido');
    const sid = randomUUID();
    sessions.set(sid, { username: user, ...USERS[user] });
    const back = (form.get('returnUrl') ?? '/migrations');
    res.writeHead(302, { location: back.startsWith('/') && !back.startsWith('//') ? back : '/migrations', 'set-cookie': `mock_session=${sid}; Path=/; HttpOnly; SameSite=Lax` });
    return res.end();
  }
  if (url.pathname === '/bff/logout') {
    const sid = cookie(req).mock_session;
    if (!session || url.searchParams.get('sid') !== sid) return problem(res, 400, 'sid inválido');
    sessions.delete(sid);
    res.writeHead(302, { location: '/', 'set-cookie': 'mock_session=; Path=/; Max-Age=0' });
    return res.end();
  }

  if (url.pathname.startsWith('/bff/') || url.pathname.startsWith('/api/')) {
    if (req.headers['x-csrf'] !== '1') return problem(res, 400, 'Cabeçalho X-CSRF ausente.');
    if (!session) return json(res, 401);
  }
  if (url.pathname === '/bff/user') {
    return json(res, 200, { name: session.name, username: session.username, roles: session.roles, logoutUrl: `/bff/logout?sid=${cookie(req).mock_session}` });
  }

  const base = '/api/onboarding/migrations';
  if (url.pathname === base && req.method === 'GET') {
    const filter = url.searchParams.get('status');
    const items = [...migrations.values()].filter(m => !filter || m.statusId === Number(filter))
      .map(m => ({ ...view(m), updatedAt: m.history.at(-1).occurredAt }))
      .sort((a, b) => b.updatedAt.localeCompare(a.updatedAt));
    return json(res, 200, items);
  }
  if (url.pathname === base && req.method === 'POST') {
    if (!session.roles.some(r => r === 'operador' || r === 'gestor')) return json(res, 403);
    const b = await body(req);
    if (!b?.consumerUnitCode) return problem(res, 400, 'Informe a unidade consumidora.');
    if (new Date(b.migrationDate) < new Date(Date.now() + 89 * 86_400_000)) return problem(res, 400, 'A migração exige 90 dias de antecedência.');
    const id = randomUUID();
    migrations.set(id, { id, consumerUnitCode: b.consumerUnitCode, migrationDate: b.migrationDate, statusId: 1,
      history: [{ previousStatus: null, newStatus: status(1), occurredAt: new Date().toISOString(), reason: null, changedBy: { id: session.username, name: session.name } }] });
    return json(res, 201, { id });
  }
  const m = url.pathname.match(/^\/api\/onboarding\/migrations\/([^/]+)(?:\/([a-z-]+))?$/);
  if (m) {
    const item = migrations.get(m[1]);
    if (!m[2] && req.method === 'GET') return item ? json(res, 200, { ...view(item), history: item.history }) : problem(res, 404, `Pedido de migração ${m[1]} não encontrado.`);
    const action = m[2];
    if (req.method !== 'POST' || !MOVES[action]) return json(res, 404);
    if (!NEED[action].some(r => session.roles.includes(r))) return json(res, 403);
    if (!item) return problem(res, 404, `Pedido de migração ${m[1]} não encontrado.`);
    const [from, to] = MOVES[action];
    if (![from].flat().includes(item.statusId)) return problem(res, 400, `Não é possível mudar o pedido de ${STATUS[item.statusId]} para ${STATUS[to]}.`);
    const b = await body(req);
    if ((action === 'reject' || action === 'cancel') && !b?.reason?.trim()) return problem(res, 400, 'Informe o motivo.');
    item.history.push({ previousStatus: status(item.statusId), newStatus: status(to), occurredAt: new Date().toISOString(), reason: b?.reason?.trim() ?? null, changedBy: { id: session.username, name: session.name } });
    item.statusId = to;
    res.writeHead(204, { 'content-security-policy': CSP }); return res.end();
  }
  if (url.pathname.startsWith('/api/')) return json(res, 404);

  // Arquivos estáticos com fallback para o index (rotas do Angular).
  const file = normalize(join(ROOT, url.pathname));
  const types = { '.js': 'text/javascript', '.css': 'text/css', '.html': 'text/html; charset=utf-8', '.svg': 'image/svg+xml', '.woff2': 'font/woff2' };
  try {
    if (!file.startsWith(ROOT) || !extname(file)) throw new Error('spa');
    const content = await readFile(file);
    res.writeHead(200, { 'content-type': types[extname(file)] ?? 'application/octet-stream', 'content-security-policy': CSP });
    res.end(content);
  } catch {
    res.writeHead(200, { 'content-type': 'text/html; charset=utf-8', 'content-security-policy': CSP });
    res.end(await readFile(join(ROOT, 'index.html')));
  }
}

createServer((req, res) => handle(req, res).catch(e => { console.error(e); json(res, 500); }))
  .listen(PORT, '127.0.0.1', () => console.log(`mock em http://127.0.0.1:${PORT}`));
