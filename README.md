<div align="center">

# ⚡ LivreWatt

**Back-office de um comercializador varejista de energia: da migração do cliente à fatura e ao risco.**

![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512BD4?logo=dotnet&logoColor=white)
[![CI](https://github.com/victorudrigues/livrewatt/actions/workflows/ci.yml/badge.svg)](https://github.com/victorudrigues/livrewatt/actions/workflows/ci.yml)
![Status](https://img.shields.io/badge/status-em%20constru%C3%A7%C3%A3o-orange)
![Último commit](https://img.shields.io/github/last-commit/victorudrigues/livrewatt)

[Problema](#-o-problema) · [Arquitetura](#-arquitetura) · [Decisões](#-decisões-e-trade-offs) · [Organização](#-organização) · [Como compilar](#-como-compilar) · [Roadmap](#-roadmap)

</div>

> Projeto de estudos com nomes e dados fictícios. As integrações com a CCEE são simuladas; prazos, pisos e fórmulas seguem as regras reais. É construído commit a commit, e este README separa com ✅ o que já existe e com ⏳ o que ainda é desenho.

**Pronto hoje (serviço Onboarding):** o pedido de migração, com a regra dos 90 dias, um ciclo de vida de seis estados com histórico de cada mudança, proteção contra alteração simultânea e evento publicado por Outbox para um consumidor idempotente; o acordo comercial da unidade, com um vigente por vez; e testes de integração com SQL Server e RabbitMQ em containers.

## 🎯 O problema

A partir de **25/11/2027**, comércios e indústrias em baixa tensão poderão escolher o fornecedor de energia, e os demais consumidores a partir de **25/11/2028** (Decreto 13.097/2026). O comercializador varejista passa a lidar com muito mais consumidores, medições e faturas, e precisa acompanhar prazos regulatórios e a própria saúde financeira.

| Dor do negócio | Resposta do sistema |
|---|---|
| A migração exige aviso de pelo menos 90 dias à distribuidora | ✅ Regra no domínio e acompanhamento do pedido, da solicitação até a ativação |
| Cada unidade consumidora tem um único varejista | ✅ Um pedido de migração em aberto e um acordo comercial vigente por unidade |
| O cliente precisa autorizar a migração e os prazos são muitos | ⏳ Consentimento registrado e calendário de prazos |
| Muitas medições, às vezes repetidas | ⏳ Importação por fila, sem duplicar |
| O consumo difere do volume contratado | ⏳ Apuração mensal, com a diferença valorada ao PLD |
| O varejista precisa provar saúde financeira à CCEE | ⏳ Painel prudencial com parâmetros por ano |

**Fora da primeira versão:** integração real com a CCEE (haverá um simulador), encargos, impostos e suprimento de última instância. A apuração simplifica as regras de mercado.

## 🏗 Arquitetura

Três serviços, cada um dono dos seus dados, conversando por eventos. Linha tracejada é o que ainda não foi construído.

```mermaid
flowchart TD
    web["Front Angular"] --> gateway["API Gateway (YARP)"]
    gateway -. login OIDC .-> keycloak["Keycloak<br/>identidade e perfis"]

    gateway --> onboarding["Onboarding<br/>ciclo do cliente:<br/>migração e acordo comercial"]
    gateway --> billing["Medição e faturamento<br/>medição, apuração e fatura"]
    gateway --> risk["Risco<br/>painel prudencial"]

    onboarding --> sqlOnb[("SQL Server<br/>Onboarding")]
    billing --> sqlBil[("SQL Server<br/>Faturamento")]
    risk --> sqlRisk[("SQL Server<br/>Risco")]

    onboarding <-->|eventos| rabbit[("RabbitMQ")]
    billing <-->|eventos| rabbit
    risk <-->|eventos| rabbit

    risk --> mongo[("MongoDB<br/>modelos de leitura")]

    classDef planned stroke-dasharray: 5 5
    class web,billing,risk,sqlBil,sqlRisk,mongo planned
```

### Fluxo principal: pedido de migração

```mermaid
sequenceDiagram
    actor U as Usuário
    participant G as API Gateway
    participant O as Onboarding
    participant DB as SQL Server
    participant MQ as RabbitMQ
    participant C as Consumidor (Inbox)

    U->>G: POST pedido de migração
    G->>O: encaminha
    O->>O: valida os 90 dias de antecedência
    alt prazo insuficiente ou unidade com pedido em aberto
        O-->>U: 400 com o motivo
    else pedido válido
        O->>DB: grava pedido, histórico e evento na mesma transação
        O-->>U: 201 Created com o id do pedido
        O->>MQ: Outbox publica MigrationRequested
        MQ->>C: entrega (pelo menos uma vez)
        C->>C: descarta o que já processou
    end
```

### Ciclo de vida do pedido

Só o agregado muda o estado, e cada mudança fica no histórico. Rejeitar e cancelar exigem um motivo. Ativo, Rejeitado e Cancelado são estados finais. Rejeitar ou cancelar libera a unidade para um novo pedido.

```mermaid
stateDiagram-v2
    state "Validado pela distribuidora" as Validado
    state "CCV assinado" as Ccv

    [*] --> Solicitado
    Solicitado --> Validado
    Solicitado --> Rejeitado
    Solicitado --> Cancelado
    Validado --> Ccv
    Validado --> Rejeitado
    Validado --> Cancelado
    Ccv --> Ativo
    Ccv --> Cancelado
    Ativo --> [*]
    Rejeitado --> [*]
    Cancelado --> [*]
```

## 🧠 Decisões e trade-offs

Toda escolha cobra um preço. Estas são as principais; as que pedem mais contexto têm um registro próprio em [`docs/adr`](docs/adr).

| Decisão | O que se ganha | O que custa |
|---|---|---|
| Serviços separados, cada um com seu banco | Evolução e falhas isoladas | Consistência eventual e mais infraestrutura |
| CQRS com MongoDB nos relatórios | Leituras prontas para a tela | Painel pode ficar alguns instantes atrasado |
| Outbox | Evento não se perde se a fila cair | Entrega repetida é possível, então o consumidor precisa ser idempotente |
| Vertical slice | Cada caso de uso fica em um lugar só | Alguma repetição entre fatias |
| Repository genérico enxuto e um repositório por agregado | Aplicação e domínio não dependem do EF Core, e as consultas específicas ficam no repositório do agregado | Mais interfaces e classes |
| Consumidor com tabela de mensagens já processadas (Inbox) | A mesma mensagem entregue duas vezes não é tratada duas vezes | Uma gravação a mais por mensagem |
| Estados do pedido como classe, com as transições dentro dela, e histórico só de inclusão | A regra de transição fica em um lugar, o banco guarda um número estável e cada mudança tem data e motivo | Mais código do que um enum, e a tabela de histórico só cresce |
| Concorrência otimista (`rowversion`) com resposta 409 | Dois operadores não sobrescrevem um ao outro e nada fica bloqueado | O cliente precisa consultar de novo e repetir a operação |
| Um pedido em aberto por unidade garantido por índice único filtrado | A regra vale mesmo com duas requisições simultâneas | O filtro do índice só aceita comparações simples no SQL Server |
| Acordo comercial separado do CCV | Cada termo tem um só significado: as condições pactuadas (período, volume e preço) são uma coisa, o instrumento de representação assinado na CCEE é outra | Dois conceitos para explicar |
| Dependências montadas na Api (composition root) | As camadas internas não conhecem o contêiner de injeção, e uma feature nova toca em um arquivo só | A Api referencia todas as camadas |
| Handlers próprios, sem MediatR | Sem dependência de licença comercial | Pipeline e registro são escritos à mão |
| Uma solução por pasta | Cada parte compila sozinha | Não há um build único na raiz |
| Cada serviço valida o token com JwtBearer, além do gateway | O serviço não confia na rede: chamar a porta dele direto não fura a segurança, e é ele que decide o perfil exigido em cada endpoint | A validação roda duas vezes por requisição |
| Negar por padrão, com política por endpoint (ler, operar, gerir) | Endpoint novo nasce fechado, e a matriz de perfis fica num lugar só | Endpoint público precisa ser declarado (`/health`) |
| Autor de cada mudança no histórico, tirado do token e passado ao domínio | A auditoria mostra quem fez cada passo, e o compilador não deixa esquecer o autor | O nome do usuário vira dado pessoal guardado pelo serviço |
| Keycloak como provedor de identidade, configurado por um realm versionado | Login, senha, bloqueio e perfis prontos, e o realm sobe igual em qualquer máquina | Mais um container para operar, e em produção ele exige banco próprio, TLS e atualizações |

> Para o volume deste projeto, um monólito modular bastaria. A divisão em serviços é proposital, para exercitar mensageria, consistência eventual e observabilidade.

## 🧰 Stack

| Camada | Tecnologias |
|---|---|
| Back-end | .NET 10, ASP.NET Core, YARP, EF Core, Rebus |
| Dados e mensageria | SQL Server, MongoDB, RabbitMQ |
| Front-end | Angular |
| Segurança | Keycloak (OpenID Connect), JwtBearer |
| Qualidade e operação | xUnit, Testcontainers, OpenTelemetry, Docker, GitHub Actions |

## 📂 Organização

<details>
<summary>Ver a estrutura de pastas</summary>

```
livrewatt/
├── .github/workflows/  integração contínua
├── api-gateway/
│   └── src/LivreWatt.ApiGateway             porta de entrada do front (YARP)
├── building-blocks/
│   ├── src/LivreWatt.BuildingBlocks.Messaging   mensageria compartilhada (Rebus + RabbitMQ)
│   └── src/LivreWatt.BuildingBlocks.Security    validação do token (JwtBearer), perfis e políticas
├── onboarding/         ciclo do cliente: migração e acordo comercial
│   ├── src/
│   │   ├── LivreWatt.Onboarding.Api                  entrada HTTP e composição das dependências
│   │   │   ├── Features                              um endpoint por caso de uso
│   │   │   ├── DependencyInjection/Features          registro do que é de cada feature
│   │   │   ├── Extensions                            AddOnboarding: banco, mensageria, repositórios e features
│   │   │   └── *ExceptionHandler.cs                  erro de negócio vira 400, 404 ou 409
│   │   ├── LivreWatt.Onboarding.Application          casos de uso
│   │   │   ├── Abstractions                          ICommandHandler e IQueryHandler
│   │   │   └── Features                              um comando ou consulta e seu handler por caso de uso
│   │   ├── LivreWatt.Onboarding.Domain               regras de negócio, sem dependências
│   │   │   ├── Aggregates                            MigrationRequest (com estados e histórico) e CommercialAgreement
│   │   │   ├── Enumerations                          base das classes de enumeração
│   │   │   ├── Exceptions                            DomainException, NotFoundException e ConcurrencyConflictException
│   │   │   ├── Inbox                                 interface das mensagens já processadas
│   │   │   └── UnitOfWork                            IUnitOfWork
│   │   ├── LivreWatt.Onboarding.Infra.Data           persistência (EF Core)
│   │   │   ├── Context                               DbContext e UnitOfWork
│   │   │   ├── Configurations                        mapeamento, uma pasta por agregado
│   │   │   ├── Repositories                          Repository genérico e um repositório por agregado
│   │   │   ├── Inbox                                 tabela e repositório das mensagens já processadas
│   │   │   └── Migrations
│   │   └── LivreWatt.Onboarding.IntegrationEvents    contratos públicos (eventos)
│   └── test
│       ├── LivreWatt.Onboarding.Tests              testes unitários do domínio
│       └── LivreWatt.Onboarding.IntegrationTests   fluxos completos com SQL Server e RabbitMQ em containers
├── docker-compose.yml  infraestrutura local
├── identity/keycloak/  realm de desenvolvimento do Keycloak (perfis, cliente do gateway)
└── global.json         fixa o SDK do .NET 10
```

**Quem conhece quem.** O Domain não depende de ninguém. A Application depende do Domain e dos eventos de integração. A Infra.Data depende só do Domain. A Api é a única que enxerga todas as camadas, e por isso é ela quem monta o grafo de dependências.

As pastas dos outros dois serviços (medição e faturamento; risco) e a `web/` entram nas próximas etapas.

</details>

## 🚀 Como compilar

Requer o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0), versão 10.0.400 ou mais nova, e o Docker para a infraestrutura.

```bash
git clone https://github.com/victorudrigues/livrewatt.git
cd livrewatt

# compilar
dotnet build api-gateway
dotnet build building-blocks
dotnet build onboarding

# testes unitários (rápidos, sem Docker)
dotnet test onboarding/test/LivreWatt.Onboarding.Tests

# todos os testes, incluindo os de integração (precisam do Docker rodando)
dotnet test onboarding

# subir RabbitMQ, SQL Server, MongoDB e Keycloak (http://localhost:8080)
cp .env.example .env        # no cmd do Windows: copy .env.example .env
docker compose up -d
```

### Rodar o Onboarding

As credenciais ficam fora do Git, em [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets). Troque os valores entre `< >` pelos seus.

```bash
dotnet user-secrets set "ConnectionStrings:Sql" "<connection string do SQL Server>" --project onboarding/src/LivreWatt.Onboarding.Api
dotnet user-secrets set "RabbitMq:ConnectionString" "amqp://dev:<RABBITMQ_PASSWORD do .env>@localhost:5672" --project onboarding/src/LivreWatt.Onboarding.Api
```

Crie o banco aplicando as migrations. O `dotnet ef` não lê as user-secrets: ele usa a variável de ambiente `ConnectionStrings__Sql` e, se ela não existir, o SQL Server Express local (`.\SQLEXPRESS`).

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update -p onboarding/src/LivreWatt.Onboarding.Infra.Data -s onboarding/src/LivreWatt.Onboarding.Api
```

Todos os endpoints exigem um access token do Keycloak (`Authorization: Bearer <token>`), com o perfil certo; sem token a resposta é 401, e com perfil insuficiente, 403. O único público é o `/health`. O login pelo navegador chega com o gateway como BFF; até lá, os exemplos abaixo mostram a forma das chamadas, e o comportamento é provado pelos testes de integração.

| Perfil | Pode |
|---|---|
| `leitura` | listar e consultar pedidos |
| `operador` | tudo do leitura, mais solicitar, validar, registrar CCV, ativar e registrar acordo comercial |
| `gestor` | tudo do operador, mais rejeitar e cancelar |

Suba a API e o gateway, cada um em um terminal, e faça um pedido de migração pelo gateway (porta 5000):

```bash
dotnet run --project onboarding/src/LivreWatt.Onboarding.Api
dotnet run --project api-gateway/src/LivreWatt.ApiGateway

curl -i -H "Authorization: Bearer <TOKEN>" -X POST http://localhost:5000/onboarding/migrations \
  -H "Content-Type: application/json" \
  -d '{"consumerUnitCode":"UC-001","migrationDate":"2027-06-30"}'

# registrar o acordo comercial da unidade (volume em MW médio, preço em R$/MWh)
curl -i -H "Authorization: Bearer <TOKEN>" -X POST http://localhost:5000/onboarding/commercial-agreements \
  -H "Content-Type: application/json" \
  -d '{"consumerUnitCode":"UC-001","startDate":"2027-07-01","endDate":"2028-06-30","contractedAverageMw":1.5,"pricePerMwh":250}'
```

A resposta é `201 Created` com o id do pedido. Com menos de 90 dias de antecedência, ou com uma unidade que já tem pedido em aberto, a resposta é `400` com o motivo. No log da API aparece o recebimento do evento, e repetir a mesma mensagem não gera novo processamento.

Troque `<ID>` pelo id devolvido para fazer o pedido avançar. Cada passo responde `204`, e um passo fora de ordem responde `400`:

```bash
curl -i -H "Authorization: Bearer <TOKEN>" -X POST http://localhost:5000/onboarding/migrations/<ID>/validate
curl -i -H "Authorization: Bearer <TOKEN>" -X POST http://localhost:5000/onboarding/migrations/<ID>/sign-contract
curl -i -H "Authorization: Bearer <TOKEN>" -X POST http://localhost:5000/onboarding/migrations/<ID>/activate
```

Para ver o estado atual e o histórico completo:

```bash
curl -i -H "Authorization: Bearer <TOKEN>" http://localhost:5000/onboarding/migrations/<ID>
```

Rejeitar e cancelar exigem o motivo (`/reject` ou `/cancel`):

```bash
curl -i -H "Authorization: Bearer <TOKEN>" -X POST http://localhost:5000/onboarding/migrations/<ID>/cancel \
  -H "Content-Type: application/json" \
  -d '{"reason":"Cliente desistiu"}'
```

Um id que não existe responde `404`, e uma alteração que perdeu a corrida para outra, `409`.

## 🗺 Roadmap

Cada etapa fecha com os testes passando e o CI verde.

| Etapa | Entrega | Status |
|---|---|---|
| Base | Estrutura, Docker Compose, CI, gateway, mensageria e pedido de migração com Outbox e Inbox | ✅ concluída |
| 1 | Acordo comercial por unidade | ✅ concluída |
| 2 | Estados e histórico do pedido de migração, com concorrência otimista | ✅ concluída |
| 3 | Consentimento e calendário de prazos | ⏳ próxima |
| 4 | Mensagens compartilhadas e eventos versionados, com teste de contrato | ⏳ |
| 5 | Medição e faturamento, com a diferença valorada ao PLD | ⏳ |
| 6 | Risco: painel prudencial com parâmetros por ano | ⏳ |
| 7 | Nível sênior: corrida no registro de acordo, ADRs, rastreamento pelo RabbitMQ, autorização por perfil e testes de falha | ⏳ |
| 8 | Tela web em Angular | ⏳ |
