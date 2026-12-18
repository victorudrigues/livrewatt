#!/usr/bin/env bash
# Utilitários de E2E sobre o agent-browser: localiza elementos pelo nome acessível do snapshot.
export AGENT_BROWSER_EXECUTABLE_PATH=${AGENT_BROWSER_EXECUTABLE_PATH:-/usr/bin/google-chrome}
ab() { timeout 40 agent-browser "$@" 2>&1 | grep -v -E "agent-proxy|www.google.com|If a host|Allowed domains|Use the Read"; }
ref() { ab snapshot -i | grep -F "$1" | head -1 | sed -E 's/.*\[ref=(e[0-9]+)\].*/@\1/'; }
clickn() { local r; r=$(ref "$1"); [ -n "$r" ] || { echo "FALHOU: elemento '$1' não encontrado"; return 1; }; ab click "$r" >/dev/null; }
filln() { local r; r=$(ref "$1"); [ -n "$r" ] || { echo "FALHOU: campo '$1' não encontrado"; return 1; }; ab fill "$r" "$2" >/dev/null; }
