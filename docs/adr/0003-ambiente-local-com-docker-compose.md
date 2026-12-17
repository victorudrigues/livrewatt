# 0003. Ambiente local inteiro com docker compose

- Estado: Aceita
- Data: 2026-12-17

## Contexto

Para ver o sistema funcionando era preciso subir a infraestrutura no Docker, configurar
user-secrets e rodar cada serviço num terminal. Quem clona o repositório para avaliar o
projeto precisa de um comando só. Dentro do Docker aparecem dois problemas que não existem
no `dotnet run`: o container não alcança o Keycloak por `localhost`, e ninguém roda o
`dotnet ef database update`.

## Decisão

- Cada serviço tem um Dockerfile multi-stage com contexto na raiz (os building blocks são
  compartilhados). Os `.csproj` são copiados antes do código, para o restore ficar em cache.
  A imagem final é a `aspnet`, sem SDK, rodando com o usuário sem privilégios da imagem.
- O front é compilado num estágio Node dentro da imagem do gateway, que o serve (ADR 0002).
- Dois endereços para o Keycloak: o navegador usa `localhost:8080` e os containers usam
  `keycloak:8080` (`KC_HOSTNAME_BACKCHANNEL_DYNAMIC`). O `iss` dos tokens continua sendo o
  público; serviços e gateway buscam a descoberta pelo nome interno (`MetadataAddress`) e
  conferem o emissor que ela declara.
- O Onboarding aplica as migrations na partida só quando `Database:MigrateOnStartup` é
  verdadeiro, o que acontece apenas no compose.
- Segredos vêm do `.env`, que não vai para o Git nem para as imagens (`.dockerignore`).
  Todas as portas são publicadas só em `127.0.0.1`.

## Alternativas descartadas

- **Migrar sempre na partida.** Com várias réplicas subindo juntas, todas tentariam alterar
  o mesmo banco, e uma migration com problema derrubaria o serviço em produção. Lá a
  migration é um passo do pipeline (script idempotente ou bundle do EF).
- **`network_mode: host` ou `host.docker.internal`.** Resolve o endereço, mas depende do
  sistema operacional e deixa de isolar os containers.
- **Emissor interno (`keycloak:8080`) nos tokens.** O navegador não conseguiria abrir a
  página de login.

## Consequências

- `docker compose up -d --build` sobe tudo em `http://localhost:5000`.
- Para depurar um serviço na IDE, sobe-se só a infraestrutura e roda-se o serviço com
  `dotnet run`; as portas do compose e do `dotnet run` são as mesmas, então os dois não
  rodam juntos.
- As chaves de Data Protection do gateway ficam dentro do container: recriá-lo derruba as
  sessões abertas. Aceitável em desenvolvimento; em produção elas vão para um armazenamento
  compartilhado.
