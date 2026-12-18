#!/usr/bin/env bash
# E2E do front contra o servidor simulado (e2e/mock-server.mjs), com o build de produção
# servido sob CSP estrita. Uso: npm run build && bash e2e/run-e2e.sh
cd "$(dirname "$0")/.." || exit 1
source e2e/ab.sh
BASE=http://127.0.0.1:5180
SHOTS=e2e/shots
PASS=0; FAIL=0
ok() { if eval "$2"; then echo "PASS $1"; PASS=$((PASS+1)); else echo "FAIL $1"; FAIL=$((FAIL+1)); fi; }
text() { ab get text "main"; }

pkill -f "e2e/mock-server.mjs" 2>/dev/null; sleep 0.5
node e2e/mock-server.mjs > e2e/mock.log 2>&1 & MOCK=$!
trap 'kill $MOCK 2>/dev/null; ab close >/dev/null' EXIT
sleep 1
mkdir -p "$SHOTS"

login() {
  ab open "$BASE/" >/dev/null; sleep 1
  clickn 'button "Entrar"' && sleep 2 && clickn "button \"Entrar como $1\"" && sleep 2
}

# 1. Entrada sem sessão
ab close >/dev/null 2>&1; ab open "$BASE/" >/dev/null; sleep 1
ok "entrada mostra o botão Entrar sem sessão" '[ -n "$(ref "button \"Entrar\"")" ]'
ab screenshot "$SHOTS/01-entrada.png" >/dev/null
ab open "$BASE/migrations" >/dev/null; sleep 1
ok "rota protegida sem sessão volta à entrada guardando o destino" 'ab get url | grep -q "returnUrl=%2Fmigrations"'
clickn 'button "Entrar"'; sleep 2
ok "Entrar leva ao login preservando o destino" 'ab get url | grep -q "/bff/login?returnUrl=%2Fmigrations"'

# 2. Gestor: lista, filtro, criação, transições, histórico com autor
login gestor
ok "gestor cai na lista após o login" 'ab get url | grep -q "/migrations$"'
ok "nome do usuário aparece no topo" 'ab get text body | grep -q "Usuario Gestor"'
ab screenshot "$SHOTS/02-lista-gestor.png" >/dev/null
ab select "select" "2" >/dev/null; sleep 1
ok "filtro por estado mostra só os validados" 'L=$(text); echo "$L" | grep -q "UC-1002" && ! echo "$L" | grep -q "UC-1001"'
ok "filtro vai para a URL (recarregável)" 'ab get url | grep -q "status=2"'
ab screenshot "$SHOTS/03-filtro-validado.png" >/dev/null

ab open "$BASE/migrations/new" >/dev/null; sleep 1
filln 'textbox "Unidade consumidora"' "UC-E2E-99"
ab fill "input[type=date]" "$(date -d '+30 days' +%Y-%m-%d)" >/dev/null
clickn 'button "Registrar pedido"'; sleep 1
ok "data com menos de 90 dias mostra o erro do servidor" 'text | grep -q "90 dias"'
ab screenshot "$SHOTS/04-erro-90-dias.png" >/dev/null
ab fill "input[type=date]" "$(date -d '+120 days' +%Y-%m-%d)" >/dev/null
clickn 'button "Registrar pedido"'; sleep 2
ok "pedido criado abre o detalhe" 'ab get url | grep -E -q "/migrations/[0-9a-f-]{36}$"'
ok "detalhe mostra o estado Solicitado" 'text | grep -q "Solicitado"'

clickn 'button "Registrar validação da distribuidora"'; sleep 2
ok "validar muda o estado" 'text | grep -q "Validado pela distribuidora"'
clickn 'button "Cancelar pedido"'; sleep 1
ok "cancelar pede o motivo" '[ -n "$(ref "textbox")" ]'
ab screenshot "$SHOTS/05-motivo-cancelamento.png" >/dev/null
filln 'textbox' "Cliente desistiu da migração."
clickn 'button "Confirmar: cancelar pedido"'
sleep 2
ok "cancelado aparece no estado" 'text | grep -q "Cancelado"'
ok "histórico mostra o motivo" 'text | grep -q "Cliente desistiu da migração."'
ok "histórico mostra o autor de cada passo" '[ "$(text | grep -c "por Usuario Gestor")" -ge 3 ]'
ok "estado final não oferece ações" '[ -z "$(ref "button \"Cancelar pedido\"")" ] && [ -z "$(ref "button \"Registrar validação")" ]'
ab screenshot "$SHOTS/06-detalhe-historico.png" >/dev/null

clickn 'button "Sair"'; sleep 2
ok "sair volta para a entrada" 'ab get url | grep -q "5180/$"'
ab open "$BASE/migrations" >/dev/null; sleep 1
ok "depois de sair a sessão não vale mais" 'ab get url | grep -q "returnUrl=%2Fmigrations"'

# 3. Leitura: só consulta
login leitura
ok "leitura não vê Novo pedido" '[ -z "$(ref "link \"Novo pedido\"")" ]'
clickn 'link "UC-1001"'; sleep 2
ok "leitura vê o detalhe sem botões de ação" '[ -z "$(ref "button \"Registrar validação")" ] && [ -z "$(ref "button \"Cancelar pedido\"")" ]'
ab screenshot "$SHOTS/07-detalhe-leitura.png" >/dev/null
ab open "$BASE/migrations/new" >/dev/null; sleep 1
ok "leitura não acessa o formulário de novo pedido" '! ab get url | grep -q "/migrations/new$"'

# 4. Operador: valida, mas não cancela
clickn 'button "Sair"'; sleep 2
login operador
clickn 'link "UC-1001"'; sleep 2
ok "operador vê validar" '[ -n "$(ref "button \"Registrar validação")" ]'
ok "operador não vê cancelar nem rejeitar" '[ -z "$(ref "button \"Cancelar pedido\"")" ] && [ -z "$(ref "button \"Rejeitar pedido\"")" ]'
ab screenshot "$SHOTS/08-detalhe-operador.png" >/dev/null

# 5. Transversais
# A CSP do servidor é script-src 'self' e style-src 'self': o app não pode depender de <script> ou <style> inline.
ok "app não injeta <style> nem <script> inline (compatível com a CSP estrita)" '[ "$(ab eval "document.querySelectorAll(\"style, script:not([src])\").length")" = "0" ]'
ok "CSP do servidor bloqueia script inline" '[ "$(ab eval "(() => { const s=document.createElement(\"script\"); s.textContent=\"window.__x=1\"; document.head.appendChild(s); return String(window.__x ?? \"bloqueado\"); })()")" = "\"bloqueado\"" ]'
ok "toda chamada à API e ao /bff/user levou X-CSRF: 1" '! grep -E "^(GET|POST) /(api/|bff/user)" e2e/mock-requests.log 2>/dev/null | grep -q "csrf=-"'

echo "RESUMO E2E: $PASS passaram, $FAIL falharam"
[ "$FAIL" -eq 0 ]
