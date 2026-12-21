#!/usr/bin/env bash
# E2E contra o sistema de verdade: Keycloak + gateway servindo o build + Onboarding.
# Uso: E2E_PASSWORD=<senha dos usuários de dev> bash e2e/run-e2e-stack.sh
# A senha vem do ambiente (a mesma do .env do Keycloak); nada de senha no repositório. O código
# TOTP sai de e2e/totp.mjs, que lê E2E_OTP_SECRET ou o KEYCLOAK_DEV_OTP_SECRET do .env da raiz.
cd "$(dirname "$0")/.." || exit 1
source e2e/ab.sh
BASE=${BASE:-http://localhost:5000}
: "${E2E_PASSWORD:?defina E2E_PASSWORD com a senha dos usuários de desenvolvimento}"
SHOTS=e2e/shots-stack
RUN=$(date +%H%M%S)
PASS=0; FAIL=0
ok() { if eval "$2"; then echo "PASS $1"; PASS=$((PASS+1)); else echo "FAIL $1"; FAIL=$((FAIL+1)); fi; }
text() { ab get text "main"; }
trap 'ab close >/dev/null' EXIT
mkdir -p "$SHOTS"
node e2e/totp.mjs >/dev/null || exit 1

# O Keycloak recusa o mesmo código duas vezes para o mesmo usuário (otpPolicyCodeReusable=false),
# então um segundo login do mesmo usuário espera o próximo intervalo de 30 s. O código sai em
# OTP_CODE, e não pelo stdout: dentro de $(...) a função rodaria num subshell e LAST_STEP se perderia.
declare -A LAST_STEP
otp() {
  local step code
  read -r step code < <(node e2e/totp.mjs)
  while [ "${LAST_STEP[$1]}" = "$step" ]; do sleep 2; read -r step code < <(node e2e/totp.mjs); done
  LAST_STEP[$1]=$step
  OTP_CODE=$code
}
login() {
  ab open "$BASE/" >/dev/null; sleep 2
  clickn 'button "Entrar"'; sleep 3
  filln 'textbox "Usuário"' "$1"
  filln 'textbox "Senha"' "$E2E_PASSWORD"
  clickn 'button "Entrar"'; sleep 3
  otp "$1"; filln 'textbox "Código de uso único"' "$OTP_CODE"
  clickn 'button "Entrar"'; sleep 4
}
logout() { clickn 'button "Sair"'; sleep 4; }
create() {
  ab open "$BASE/migrations/new" >/dev/null; sleep 2
  filln 'textbox "Unidade consumidora"' "$1"
  ab fill "input[type=date]" "$(date -d '+120 days' +%Y-%m-%d)" >/dev/null
  clickn 'button "Registrar pedido"'; sleep 3
}

# 1. Sem sessão
ab close >/dev/null 2>&1
ab open "$BASE/migrations" >/dev/null; sleep 2
ok "rota protegida sem sessão volta à entrada guardando o destino" 'ab get url | grep -q "returnUrl=%2Fmigrations"'
ab open "$BASE/signin-oidc?code=reaproveitado&state=vencido" >/dev/null; sleep 2
ok "retorno de login inválido volta à entrada com aviso" 'ab get url | grep -q "acesso=falhou" && ab get text body | grep -q "O acesso não foi concluído"'
clickn 'button "Entrar"'; sleep 3
ok "Entrar leva à página de login do Keycloak" 'ab get url | grep -q "localhost:8080/realms/livrewatt/"'
ok "a URL de login não carrega segredo nem token" '! ab get url | grep -E -q "client_secret|access_token|id_token"'
ab screenshot "$SHOTS/01-login-keycloak.png" >/dev/null
ok "a página de acesso usa o tema do LivreWatt em português" 'ab get text body | grep -q "Entre com a sua conta da empresa"'
ok "o campo pede só o nome de usuário" '[ -n "$(ref "textbox \"Usuário\"")" ] && ! ab snapshot -i | grep -q "Usuário ou e-mail"'
filln 'textbox "Usuário"' "gestor@livrewatt.example"; filln 'textbox "Senha"' "$E2E_PASSWORD"; clickn 'button "Entrar"'; sleep 3
ok "e-mail com a senha certa não serve para entrar" 'ab get text body | grep -q "Usuário ou senha incorretos" && [ -z "$(ref "textbox \"Código de uso único\"")" ]'
filln 'textbox "Usuário"' "gestor"; filln 'textbox "Senha"' "senha-errada"; clickn 'button "Entrar"'; sleep 3
ok "senha errada mostra o erro em português e continua no Keycloak" 'ab get text body | grep -q "Usuário ou senha incorretos" && ab get url | grep -q "localhost:8080"'
filln 'textbox "Senha"' "$E2E_PASSWORD"; clickn 'button "Entrar"'; sleep 3
ok "senha certa não basta: o Keycloak pede o código TOTP" '[ -n "$(ref "textbox \"Código de uso único\"")" ] && ab get url | grep -q "localhost:8080"'
filln 'textbox "Código de uso único"' "000000"; clickn 'button "Entrar"'; sleep 3
ok "código errado é recusado e não abre sessão" 'ab get text body | grep -q "Código autenticador inválido" && ab get url | grep -q "localhost:8080"'
otp gestor; CODE=$OTP_CODE; filln 'textbox "Código de uso único"' "$CODE"; clickn 'button "Entrar"'; sleep 4
ok "senha e código certos abrem a sessão" 'ab get url | grep -q "^$BASE/"'
ab close >/dev/null 2>&1
ab open "$BASE/" >/dev/null; sleep 2; clickn 'button "Entrar"'; sleep 3
filln 'textbox "Usuário"' "gestor"; filln 'textbox "Senha"' "$E2E_PASSWORD"; clickn 'button "Entrar"'; sleep 3
filln 'textbox "Código de uso único"' "$CODE"; clickn 'button "Entrar"'; sleep 3
ok "o mesmo código não serve para um segundo login" 'ab get text body | grep -q "Código autenticador inválido"'

ab close >/dev/null 2>&1; ab open "$BASE/" >/dev/null; sleep 2
ok "o condutor fica na altura do botão Entrar, mesmo sob a CSP" '[ "$(ab eval "(() => { const b = document.querySelector(\".entry-enter\").getBoundingClientRect(); const w = document.querySelector(\".entry-wire\").getBoundingClientRect(); return Math.abs((b.top + b.height / 2) - w.top) < 4; })()")" = "true" ]'
ab press Enter >/dev/null; sleep 3
ok "Enter na tela de entrada leva à página de acesso" 'ab get url | grep -q "localhost:8080/realms/livrewatt/"'

# 2. Gestor: login real, criação, transições e histórico com autor
login gestor
ok "gestor volta ao app depois do login" 'ab get url | grep -q "^$BASE/migrations"'
ok "nome vindo do token aparece no topo" 'ab get text body | grep -q "Usuario Gestor"'
ok "nenhum token fica acessível ao JavaScript" '[ "$(ab eval "document.cookie")" = "\"\"" ] && [ "$(ab eval "JSON.stringify(Object.keys(localStorage)).concat(JSON.stringify(Object.keys(sessionStorage)))")" = "\"[][]\"" ]'
ab screenshot "$SHOTS/02-lista-gestor.png" >/dev/null
ok "corpo acima de 64 KB é recusado pelo gateway (413)" '[ "$(ab eval "fetch(\"/api/onboarding/migrations\", {method:\"POST\", headers:{\"X-CSRF\":\"1\",\"Content-Type\":\"application/json\"}, body: JSON.stringify({consumerUnitCode: \"x\".repeat(70000), migrationDate: \"2027-06-01\"})}).then(r => r.status)")" = "413" ]'
# Sessão encerrada pelo admin do Keycloak: o aviso chega ao gateway por back-channel logout e
# o cookie deixa de valer na hora. Precisa da senha do admin; sem ela, a verificação é pulada.
if [ -n "$KC_ADMIN_PASSWORD" ]; then
  KC=${KC:-http://localhost:8080}
  ADMIN_TOKEN=$(curl -s --noproxy '*' -d grant_type=password -d client_id=admin-cli -d username=admin --data-urlencode "password=$KC_ADMIN_PASSWORD" "$KC/realms/master/protocol/openid-connect/token" | python3 -c 'import sys,json; print(json.load(sys.stdin)["access_token"])')
  GESTOR_ID=$(curl -s --noproxy '*' -H "Authorization: Bearer $ADMIN_TOKEN" "$KC/admin/realms/livrewatt/users?username=gestor&exact=true" | python3 -c 'import sys,json; print(json.load(sys.stdin)[0]["id"])')
  curl -s --noproxy '*' -o /dev/null -X POST -H "Authorization: Bearer $ADMIN_TOKEN" "$KC/admin/realms/livrewatt/users/$GESTOR_ID/logout"; sleep 2
  ok "sessão encerrada no Keycloak deixa de valer no gateway na hora (back-channel logout)" '[ "$(ab eval "fetch(\"/bff/user\", {headers:{\"X-CSRF\":\"1\"}}).then(r => r.status)")" = "401" ]'
  login gestor
else
  echo "SKIP back-channel logout (defina KC_ADMIN_PASSWORD para verificar)"
fi

ab open "$BASE/migrations/new" >/dev/null; sleep 2
filln 'textbox "Unidade consumidora"' "UC-STACK-A$RUN"
ab fill "input[type=date]" "$(date -d '+30 days' +%Y-%m-%d)" >/dev/null
clickn 'button "Registrar pedido"'; sleep 3
ok "regra dos 90 dias vem do servidor" 'text | grep -q "90 dias"'
ab fill "input[type=date]" "$(date -d '+120 days' +%Y-%m-%d)" >/dev/null
clickn 'button "Registrar pedido"'; sleep 3
ok "pedido criado abre o detalhe" 'ab get url | grep -E -q "/migrations/[0-9a-f-]{36}$"'
clickn 'button "Registrar validação da distribuidora"'; sleep 3
ok "validação passa pelo gateway e muda o estado" 'text | grep -q "Validado pela distribuidora"'
clickn 'button "Cancelar pedido"'; sleep 1
filln 'textbox' "Cliente desistiu."
clickn 'button "Confirmar: cancelar pedido"'; sleep 3
ok "cancelamento registra o motivo" 'text | grep -q "Cliente desistiu."'
ok "histórico mostra o autor de cada passo" '[ "$(text | grep -c "por Usuario Gestor")" -ge 3 ]'
ab screenshot "$SHOTS/03-detalhe-historico.png" >/dev/null

create "UC-STACK-B$RUN"
ok "segundo pedido fica Solicitado para os outros perfis" 'text | grep -q "Solicitado"'
logout
ok "sair passa pelo Keycloak e volta à entrada" 'ab get url | grep -q "^$BASE/\?$"'
ab open "$BASE/migrations" >/dev/null; sleep 2
ok "depois de sair a sessão não vale mais" 'ab get url | grep -q "returnUrl=%2Fmigrations"'

# 3. Leitura: só consulta
login leitura
ok "leitura não vê Novo pedido" '[ -z "$(ref "link \"Novo pedido\"")" ]'
clickn "link \"UC-STACK-B$RUN\""; sleep 3
ok "leitura vê o detalhe sem ações" '[ -z "$(ref "button \"Registrar validação")" ] && [ -z "$(ref "button \"Cancelar pedido\"")" ]'
ok "chamada direta de escrita é negada no servidor (403)" '[ "$(ab eval "fetch(\"/api/onboarding/migrations/\" + location.pathname.split(\"/\").pop() + \"/cancel\", {method:\"POST\", headers:{\"X-CSRF\":\"1\",\"Content-Type\":\"application/json\"}, body:JSON.stringify({reason:\"x\"})}).then(r => r.status)")" = "403" ]'
ok "sem o cabeçalho X-CSRF a API recusa (400)" '[ "$(ab eval "fetch(\"/api/onboarding/migrations\").then(r => r.status)")" = "400" ]'
logout

# 4. Operador: valida, mas não cancela
login operador
clickn "link \"UC-STACK-B$RUN\""; sleep 3
ok "operador não vê cancelar nem rejeitar" '[ -z "$(ref "button \"Cancelar pedido\"")" ] && [ -z "$(ref "button \"Rejeitar pedido\"")" ]'
clickn 'button "Registrar validação da distribuidora"'; sleep 3
ok "operador valida e o histórico registra o operador" 'text | grep -q "por Usuario Operador"'
ab screenshot "$SHOTS/04-detalhe-operador.png" >/dev/null

# 5. Transversais
# Só vale quando a página vem do gateway; o ng serve entrega o index sem a CSP.
if curl -s -I "$BASE/" | grep -qi "^content-security-policy:"; then
  ok "CSP do gateway bloqueia script inline" '[ "$(ab eval "(() => { const s=document.createElement(\"script\"); s.textContent=\"window.__x=1\"; document.head.appendChild(s); return String(window.__x ?? \"bloqueado\"); })()")" = "\"bloqueado\"" ]'
else
  echo "SKIP CSP: $BASE não é o gateway"
fi
logout

echo "RESUMO E2E (sistema real): $PASS passaram, $FAIL falharam"
[ "$FAIL" -eq 0 ]
