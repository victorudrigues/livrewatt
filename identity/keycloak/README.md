# Keycloak: identidade do LivreWatt (somente desenvolvimento)

O Keycloak é o provedor de identidade (IdP) do projeto: faz o login, guarda usuários e perfis e emite os
tokens. Ele entra como infraestrutura, no mesmo nível do SQL Server e do RabbitMQ: o LivreWatt o
**configura**, não o programa. Login, senha e perfis são um subdomínio genérico, então adotamos uma
solução pronta em vez de construir.

> Esta configuração é **só para desenvolvimento**. O modo `start-dev` e a importação do realm na subida
> não são para produção (veja "O que não vai para produção").

## Como subir

1. Garanta no `.env` (nunca versionado) as variáveis `KEYCLOAK_ADMIN_PASSWORD`,
   `KEYCLOAK_GATEWAY_CLIENT_SECRET` e `KEYCLOAK_DEV_USER_PASSWORD`. O `.env.example` mostra os nomes.
2. `docker compose up -d keycloak`
3. Console de administração: <http://localhost:8080> (usuário `admin`, senha `KEYCLOAK_ADMIN_PASSWORD`).
4. Descoberta OIDC: <http://localhost:8080/realms/livrewatt/.well-known/openid-configuration>

O container não tem volume: cada `docker compose up` cria um Keycloak novo a partir de
`realm-dev/livrewatt-realm.json`. Isso é proposital, porque o realm é "configuração como código". Para
mudar algo, edite o JSON e recrie o container (`docker compose rm -sf keycloak` e depois `up -d`). A
importação é ignorada quando o realm já existe, então mudanças feitas só pelo console somem na recriação.

## Tema de login

A página de usuário e senha é do Keycloak, com o tema `themes/livrewatt` (herda as páginas do tema
`base` e troca só o visual e alguns textos em português). Ela começa no mesmo quadro em que termina a
animação da tela de entrada do app: fundo âmbar e a folha com o formulário. Assim o login parece parte
do LivreWatt, mas a senha é digitada só no Keycloak (ADR 0005).

O compose monta a pasta como somente leitura e o `start-dev` não guarda os temas em cache: basta
recarregar a página depois de editar o CSS ou as mensagens. Em produção o tema vai dentro da imagem
do Keycloak, e não por volume.

## Usuários de teste

A senha dos três é o valor de `KEYCLOAK_DEV_USER_PASSWORD`.

| Usuário | Perfil (realm role) | Pode |
|---|---|---|
| `leitura` | `leitura` | consultar pedidos e acordos |
| `operador` | `operador` | solicitar, validar, registrar CCV, ativar, registrar acordo |
| `gestor` | `gestor` | tudo do operador, mais rejeitar e cancelar |

A hierarquia (gestor inclui operador, que inclui leitura) **não** está no Keycloak: cada usuário tem um
único perfil, e quem aplica a regra são as políticas do .NET. Assim a regra vale mesmo se trocarmos de
provedor.

## Contrato do token

O access token que o gateway repassa aos serviços traz:

| Claim | Valor | Uso |
|---|---|---|
| `iss` | `http://localhost:8080/realms/livrewatt` | o serviço confere o emissor |
| `aud` | `livrewatt-api` | o serviço confere a audiência |
| `sub` | id do usuário | autor da mudança no histórico |
| `name`, `preferred_username` | nome legível | exibição |
| `realm_access.roles` | `["leitura"]`, `["operador"]` ou `["gestor"]` | autorização por perfil |
| `exp` | 5 minutos após `iat` | vida curta |

Não há `email` no token (minimização de dados) nem perfis do sistema como `offline_access`.

## O que o realm configura e por quê

| Decisão | Motivo |
|---|---|
| Cliente `livrewatt-gateway` **confidencial**, com segredo | o gateway é o BFF: faz o OIDC no servidor e guarda os tokens; o navegador só recebe cookie (RFC 10017, padrão BFF) |
| **PKCE S256 exigido** | protege o código de autorização contra interceptação; `plain` é recusado |
| Fluxo implícito, *direct access grants* (senha) e *service account* **desligados** | o implícito é depreciado e o fluxo de senha é proibido pelo RFC 10017 |
| `redirect_uri` **exata** (`http://localhost:5000/signin-oidc` do gateway e `http://localhost:4200/signin-oidc` do `ng serve`) | sem curinga: o RFC exige correspondência exata |
| Perfis também no ID token (claim `roles`) | o gateway mostra ao front quais ações exibir sem abrir o access token, que é só para as APIs |
| `fullScopeAllowed=false` e *scope mapping* dos 3 perfis | o token leva só os perfis do LivreWatt, sem `uma_authorization` e afins |
| Sem `offline_access` | o refresh token fica preso à sessão SSO, que dá para revogar |
| *Audience mapper* `livrewatt-api` | o Keycloak não coloca o `aud` da API por padrão; sem ele o serviço rejeita com 401 |
| Escopos padrão mínimos (`acr`, `profile`, `roles`, `basic`) | sem `email` e sem `web-origins` (não há CORS entre navegador e Keycloak num BFF) |
| Access token de 5 min e refresh token com rotação (`revokeRefreshToken`) | reduz o valor de um token roubado; reusar um refresh token derruba a cadeia |
| Bloqueio por força bruta (5 falhas) | desacelera adivinhação de senha |
| Auto-cadastro desligado, política de senha `length(12)` | o back-office é para funcionários: quem cria usuários é o administrador |
| *Back-channel logout* para `${LIVREWATT_GATEWAY_BACKCHANNEL_LOGOUT_URL}` | sessão encerrada no Keycloak (admin derrubando o usuário, logout em outro cliente) deixa de valer no gateway na próxima requisição (ADR 0007) |
| Segredo e senhas por `${VARIÁVEL}` | o JSON não contém segredo; os valores vêm do `.env` (recurso de placeholders do `--import-realm`) |

## Verificação

A configuração foi verificada contra o Keycloak 26.7.5 rodando de verdade, com login real
(Authorization Code + PKCE) nos três usuários e tentativas dos ataques comuns: PKCE ausente ou `plain`,
fluxo implícito e híbrido, `redirect_uri` alterado, password grant, `client_credentials`, code e refresh
token reutilizados, segredo errado e força bruta. Todos foram recusados como esperado.

A validação do token pelo lado do .NET (JwtBearer: assinatura, emissor, audiência e perfis) fica nos
testes de integração do Onboarding.

Conferência rápida depois de subir: abra
<http://localhost:8080/realms/livrewatt/.well-known/openid-configuration> e confira que o `issuer` é
`http://localhost:8080/realms/livrewatt`.

## Operação: trocar a senha de alguém

Redefinir a senha pelo console (*Users > usuário > Credentials > Reset password*) **não encerra a
sessão** que já está aberta. Foi verificado no Keycloak 26.7.5: depois do `reset-password`, a sessão
do usuário continuou ativa e o gateway seguiu respondendo 200 (ADR 0007).

Quando a troca for por suspeita de acesso indevido, ou por desligamento, faça também:

1. Na aba *Sessions* do mesmo usuário, clique em *Sign out*.
2. Confira que a aba ficou vazia.

O *Sign out* dispara o back-channel logout, e o gateway recusa o cookie dessa pessoa já na
requisição seguinte. Para tirar o acesso de vez, desligue também *Enabled* na aba *Details*.

## O que não vai para produção

- `start-dev` e `--import-realm`: o guia oficial do Keycloak trata o modo de desenvolvimento como
  inseguro por padrão e a importação na subida como algo de desenvolvimento.
- Usuários de teste e a senha única entre eles.
- Redirecionamento para `localhost` e `sslRequired=external`.
- Banco interno (H2) e instância única.

Em produção: `start --optimized`, hostname fixo e HTTPS, banco de produção, proxy reverso, console de
administração separado do login público e segredos no cofre. O passo a passo vai em `PRODUCTION.md`, num
commit próprio.

## Portas

O compose publica só `127.0.0.1:8080`. A porta de gerenciamento (9000, usada pelo healthcheck) não é
publicada: fica dentro da rede do container.
