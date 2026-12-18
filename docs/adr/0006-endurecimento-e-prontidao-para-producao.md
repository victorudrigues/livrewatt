# 0006. Endurecimento do ambiente local e o que falta para produção

- Estado: Aceita
- Data: 2026-12-18

## Contexto

Uma revisão de segurança item a item (CORS, senhas, cookies, controle de acesso, injeção,
XSS, CSRF, cabeçalhos, limites, dependências, segredos, criptografia, erros, monitoramento e
backup) encontrou pontos abertos em dois grupos:

- Coisas que dá para resolver já, no código e no compose, sem depender de onde o sistema vai
  rodar.
- Coisas que só fazem sentido com um ambiente de produção definido (rede, certificados,
  cofre de segredos, banco gerenciado). Fazer agora seria inventar uma infraestrutura que
  não existe.

## Decisão

Resolvido agora:

- **Cabeçalhos de proxy.** O gateway aceita `X-Forwarded-For` e `X-Forwarded-Proto` só de
  endereços listados em `ForwardedHeaders:KnownProxies` e `KnownNetworks`, com um salto no
  máximo. Sem isso, atrás de um proxy com TLS, o `redirect_uri` do login sairia em `http`,
  e o limite por IP enxergaria só o proxy. Aceitar o cabeçalho de qualquer um seria pior:
  o cliente escolheria o próprio IP e escaparia do limite.
- **Tamanho da entrada.** Gateway e Onboarding recusam corpo acima de 64 KB (413). O domínio
  valida o código da unidade consumidora (até 40 caracteres), o motivo da mudança de estado
  (até 500) e o formato de volume e preço do acordo (`decimal(18,6)` e `decimal(18,2)`), com as
  mesmas constantes usadas no mapeamento do EF: antes, um valor maior chegava ao banco e
  voltava como 500, ou era arredondado sem aviso.
- **Retorno do login inválido.** Um `/signin-oidc` com state vencido, link reaproveitado ou
  acesso negado volta para a entrada com aviso, em vez de uma página de erro.
- **Erro sem detalhe interno.** O gateway responde a exceção não tratada com ProblemDetails
  genérico em qualquer ambiente. Em Development, sem isso, a página de exceção do ASP.NET Core
  mostrava pilha, cabeçalhos e cookies.
- **Recusas no log.** Todo 401, 403 e 429 do gateway vira um evento de log com o mesmo formato
  (`EventId` 4001, sem a query string), pronto para um coletor contar e alertar. O 401 da
  pergunta "quem está logado?" antes do login fica de fora, porque é resposta normal.
- **Sessão encerrada no Keycloak cai no gateway** (back-channel logout, ADR 0007).
- **Dependabot** semanal para NuGet, npm, SDK do .NET, imagens Docker e actions. Cada PR
  passa pelo mesmo CI da ADR 0004.
- **Chaves do Data Protection** num volume (`gateway-keys`) e com nome de aplicação fixo:
  recriar o gateway não derruba as sessões, e duas instâncias leem os cookies uma da outra.
- **Login próprio da aplicação no SQL Server** (`livrewatt_app`), criado por um serviço que
  roda uma vez na subida (`sqlserver-init`). O `sa` fica só para administração.

Fica para quando houver ambiente de produção:

- **TLS em todo o caminho.** HTTPS no proxy de borda, `Encrypt=True` sem
  `TrustServerCertificate` no SQL Server, AMQPS no RabbitMQ, TLS no MongoDB e Keycloak em
  modo `start` com certificado. Hoje o tráfego entre containers é em texto claro, numa rede
  que só existe na máquina do desenvolvedor.
- **`ASPNETCORE_ENVIRONMENT=Production`.** O compose usa `Development`, que mostra detalhes de
  exceção. Em produção os erros saem só como ProblemDetails, sem pilha.
- **Criptografia em repouso.** TDE ou disco cifrado no SQL Server e no MongoDB.
- **Proteção das chaves do Data Protection.** No volume elas ficam em texto claro. Em
  produção vão para armazenamento compartilhado e são cifradas com certificado ou cofre de
  chaves (`ProtectKeysWith...`).
- **Identidades separadas no banco.** Em desenvolvimento o `livrewatt_app` é `db_owner` do
  próprio banco porque o serviço aplica as migrations ao subir. Em produção a migration é
  passo do pipeline, com uma identidade que pode alterar o esquema, e o serviço roda com
  leitura e escrita apenas.
- **Segredos em cofre** (Key Vault ou equivalente), não em `.env`.
- **Backup com restauração testada** do SQL Server e do MongoDB, com retenção definida.
  Backup que nunca foi restaurado não conta.
- **Monitoramento.** Os eventos de recusa já saem no log do gateway. Faltam coletor central,
  métricas e alertas (rajada de 401 de um IP, login com falha em sequência no Keycloak, 5xx,
  fila parada).
- **Limite por IP no login.** O login acontece no Keycloak, fora do gateway. Ele bloqueia por
  usuário (5 falhas), mas não por IP, e esse bloqueio pode ser usado para travar a conta de
  alguém. O limite por IP vai no proxy em frente ao Keycloak.

## Alternativas descartadas

- **`ForwardedHeaders` aceitando qualquer origem** (`KnownProxies` vazio e sem filtro). É o
  atalho comum e permite forjar o IP.
- **Limite de tamanho só no banco.** O usuário veria erro 500, e o banco faria um trabalho
  que a primeira camada já podia recusar.
- **Criar o login da aplicação pelo próprio serviço na partida.** O serviço precisaria da
  senha do `sa`, que é justamente o que se quer tirar dele.
- **Montar a infraestrutura de produção agora.** Sem um destino real (nuvem, rede,
  certificados), seria configuração que ninguém executa e que envelhece errada.

## Consequências

- Atrás de um proxy, o endereço dele precisa ser declarado em cada ambiente.
- O `.env` ganha `SQL_APP_PASSWORD`. Quem já tem um `.env` precisa acrescentar a variável.
- A subida do compose tem um passo a mais (`sqlserver-init`), que precisa terminar com
  sucesso antes do Onboarding.
- Dependabot abre PRs toda semana; revisá-los passa a ser rotina.
- A lista de pendências acima é o roteiro para colocar o sistema em produção.
