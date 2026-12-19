# LivreWatt Web

Front em Angular 22 do back-office. Não guarda token: a sessão é um cookie HttpOnly do
gateway (BFF), e toda chamada leva o cabeçalho `X-CSRF: 1`. O que cada perfil vê é só
conveniência de tela; quem decide é o serviço, que valida o token de novo.

```bash
npm ci
npm start          # ng serve em :4200, com proxy de /bff, /api e callbacks OIDC para o gateway (:5000)
npm test           # testes unitários (Vitest)
npm run build      # dist/web/browser, servido pelo gateway
```

## Testes de ponta a ponta

Os dois roteiros usam o [agent-browser](https://github.com/vercel-labs/agent-browser) com o
Chrome do sistema (`AGENT_BROWSER_EXECUTABLE_PATH`, padrão `/usr/bin/google-chrome`).

| Comando | Contra o quê |
|---|---|
| `npm run e2e` | build + servidor simulado (`e2e/mock-server.mjs`), com a mesma CSP do gateway; não precisa de mais nada |
| `E2E_PASSWORD=... npm run e2e:stack` | sistema real: Keycloak, gateway e Onboarding no ar. `E2E_PASSWORD` é a senha dos usuários de desenvolvimento (`KEYCLOAK_DEV_USER_PASSWORD` do `.env`); o código TOTP sai de `e2e/totp.mjs`, que lê `E2E_OTP_SECRET` ou o `KEYCLOAK_DEV_OTP_SECRET` do `.env`; `BASE` muda o endereço (padrão `http://localhost:5000`) |

As telas ficam em `e2e/shots` e `e2e/shots-stack`, fora do Git.

## Fonte

A Archivo vem do pacote `@fontsource-variable/archivo` e é servida pelo próprio sistema, sem
servidor externo. Ela é distribuída sob a SIL Open Font License 1.1, que exige o aviso de
copyright e a licença junto de cada cópia da fonte. Por isso `public/licenses/archivo/OFL.txt` vai
no build, e o tema do Keycloak leva o seu em `resources/fonts/OFL.txt`. Os dois não podem ser apagados.
