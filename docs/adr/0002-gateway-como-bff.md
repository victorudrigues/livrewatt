# 0002. Gateway como BFF: tokens no servidor, navegador só com cookie

- Estado: Aceita
- Data: 2026-12-17

## Contexto

O front é um SPA Angular de primeira parte que lida com dados pessoais de consumidores
(LGPD). Num SPA, qualquer script injetado na página (XSS) roda com os mesmos poderes da
aplicação e pode ler tokens guardados no navegador, inclusive em `sessionStorage`.
O RFC 10017 (OAuth 2.0 for Browser-Based Applications) não recomenda o cliente OAuth só no
navegador para aplicações sensíveis e descreve o BFF como o padrão para esse caso.

## Decisão

- O gateway (YARP) é o cliente OIDC confidencial: faz o login com Authorization Code, PKCE e
  PAR, guarda access, refresh e ID token na sessão e entrega ao navegador um cookie
  `__Host-Http-livrewatt` (`HttpOnly`, `Secure`, `SameSite=Lax`). O prefixo `__Host-Http-`,
  recomendado pela RFC 10017, faz o navegador exigir `Secure`, `HttpOnly` e `Path=/`, proibir
  `Domain` e recusar o cookie gravado por script. Navegador sem suporte ao prefixo aplica as
  regras do `__Host-`. (Até 21/12/2026 o nome era `__Host-livrewatt`; a troca encerrou uma vez
  as sessões abertas.)
- `/api/**` é encaminhado com o access token do usuário, renovado pela
  `Duende.AccessTokenManagement` (Apache 2.0). Se a renovação falha, a sessão local cai e a
  resposta é `401`. O cookie do navegador não é repassado ao serviço.
- CSRF: chamadas de script exigem `X-CSRF: 1`; o logout exige o `sid` da sessão.
- O SPA é servido pelo próprio gateway, na mesma origem: não há CORS.
- Cada serviço continua validando o token (`BuildingBlocks.Security`), como segunda barreira.

## Alternativas descartadas

- **Token no navegador (MSAL ou oidc-client no Angular).** Mais simples, mas expõe tokens a
  XSS e depende de renovação silenciosa em iframe, que navegadores vêm bloqueando.
- **Duende BFF pronto.** Menos código, mas exige licença paga em produção e esconde as peças
  que o projeto quer mostrar.
- **`SameSite=Strict`.** O cookie criado na volta do Keycloak não acompanharia a navegação
  seguinte, que nasce de outro site. A proteção contra CSRF fica com o cabeçalho.

## Consequências

- Um XSS ainda consegue fazer chamadas enquanto a página está aberta, mas não consegue levar
  o token embora para usá-lo depois. A CSP estrita reduz esse risco.
- Os tokens ficam no cookie criptografado, dividido em partes. Com várias instâncias do
  gateway, as chaves de Data Protection precisam ser compartilhadas; uma loja de sessão no
  servidor (`ITicketStore`) reduziria o tamanho do cookie.
- O gateway guarda um segredo, que vem de user-secrets ou do ambiente, nunca do Git.
