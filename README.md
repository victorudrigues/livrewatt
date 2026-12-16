<div align="center">

# ⚡ LivreWatt

**Da migração para o mercado livre de energia até a fatura.**

![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512BD4?logo=dotnet&logoColor=white)
[![CI](https://github.com/victorudrigues/livrewatt/actions/workflows/ci.yml/badge.svg)](https://github.com/victorudrigues/livrewatt/actions/workflows/ci.yml)
![Status](https://img.shields.io/badge/status-em%20constru%C3%A7%C3%A3o-orange)
![Último commit](https://img.shields.io/github/last-commit/victorudrigues/livrewatt)

[Problema](#-o-problema) · [Arquitetura](#-arquitetura) · [Decisões](#-decisões-e-trade-offs) · [Organização](#-organização) · [Como compilar](#-como-compilar) · [Roadmap](#-roadmap)

</div>

> Projeto de estudos com nomes e dados fictícios. Hoje existem a estrutura inicial, a infraestrutura local, a integração contínua, o gateway, a mensageria e o primeiro caso de uso do Onboarding: o pedido de migração, com a regra dos 90 dias, persistência, evento publicado por Outbox, consumidor idempotente e testes de integração com containers, além do registro de acordos comerciais, com um acordo vigente por unidade. O restante do que está descrito abaixo é o desenho do sistema, construído commit a commit conforme o [roadmap](#-roadmap).

## 🎯 O problema

A partir de **25/11/2027**, comércios e indústrias em baixa tensão poderão escolher o fornecedor de energia, e os demais consumidores a partir de **25/11/2028** (Decreto 13.097/2026). O comercializador varejista passa a lidar com muito mais consumidores, medições e faturas.

| Dor do negócio | Resposta do sistema |
|---|---|
| A migração exige aviso de pelo menos 90 dias à distribuidora | Regra no domínio e acompanhamento do pedido |
| Cada unidade consumidora tem um único varejista | Um acordo comercial vigente por unidade |
| Muitas medições, às vezes repetidas | Importação por fila, sem duplicar |
| O consumo difere do volume contratado | Apuração mensal, com a diferença valorada ao PLD |
| Falta visão da carteira | Painéis de consumo e exposição |

**Fora da primeira versão:** integração real com a CCEE (haverá um simulador), encargos, impostos e suprimento de última instância. A apuração simplifica as regras de mercado.

## 🏗 Arquitetura

```mermaid
flowchart TD
    web["Front Angular"] --> gateway["API Gateway (YARP)"]
    web -. login .-> entra["Microsoft Entra ID"]

    subgraph escrita["Serviços de negócio"]
        onboarding["Onboarding<br/>migração e acordos comerciais"]
        metering["Metering<br/>medições"]
        invoicing["Invoicing<br/>apuração e fatura"]
    end

    gateway -->|operações| escrita
    gateway -->|painéis| insights["Insights<br/>painéis"]

    escrita --> sql[("SQL Server<br/>um banco por serviço")]
    escrita <-->|eventos| rabbit[("RabbitMQ")]
    rabbit -->|eventos| insights
    insights --> mongo[("MongoDB<br/>modelos de leitura")]
```

### Fluxo principal: pedido de migração

```mermaid
sequenceDiagram
    actor U as Usuário
    participant G as API Gateway
    participant O as Onboarding
    participant DB as SQL Server
    participant MQ as RabbitMQ
    participant C as Consumidores

    U->>G: POST pedido de migração
    G->>O: encaminha
    O->>O: valida os 90 dias de antecedência
    alt prazo insuficiente ou unidade já com pedido
        O-->>U: 400 com o motivo
    else pedido válido
        O->>DB: grava pedido e evento na mesma transação
        O-->>U: 201 Created com o id do pedido
        O->>MQ: Outbox publica MigrationRequested
        MQ->>C: entrega (pelo menos uma vez)
        C->>C: descarta o que já processou
    end
```

## 🧠 Decisões e trade-offs

Toda escolha cobra um preço. Estas são as principais:

| Decisão | O que se ganha | O que custa |
|---|---|---|
| Serviços separados, cada um com seu banco | Evolução e falhas isoladas | Consistência eventual e mais infraestrutura |
| CQRS com MongoDB nos relatórios | Leituras prontas para a tela | Painel pode ficar alguns instantes atrasado |
| Outbox | Evento não se perde se a fila cair | Entrega repetida é possível, então o consumidor precisa ser idempotente |
| Vertical slice | Cada caso de uso fica em um lugar só | Alguma repetição entre fatias |
| Repository genérico enxuto e um repositório por agregado | Aplicação e domínio não dependem do EF Core, e as consultas específicas ficam no repositório do agregado | Mais interfaces e classes |
| Consumidor com tabela de mensagens já processadas (Inbox) | A mesma mensagem entregue duas vezes não é tratada duas vezes | Uma gravação a mais por mensagem |
| Dependências montadas na Api (composition root) | As camadas internas não conhecem o contêiner de injeção, e uma feature nova toca em um arquivo só | A Api referencia todas as camadas |
| Handlers próprios, sem MediatR | Sem dependência de licença comercial | Pipeline e registro são escritos à mão |
| Uma solução por pasta | Cada parte compila sozinha | Não há um build único na raiz |

> Para o volume deste projeto, um monólito modular bastaria. A divisão em serviços é proposital, para exercitar mensageria, consistência eventual e observabilidade.

## 🧰 Stack

| Camada | Tecnologias |
|---|---|
| Back-end | .NET 10, ASP.NET Core, YARP, EF Core, Rebus |
| Dados e mensageria | SQL Server, MongoDB, RabbitMQ |
| Front-end | Angular |
| Segurança | Microsoft Entra ID |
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
│   └── src/LivreWatt.BuildingBlocks.Messaging   mensageria compartilhada (Rebus + RabbitMQ)
├── onboarding/         migração de consumidores
│   ├── src/
│   │   ├── LivreWatt.Onboarding.Api                  entrada HTTP e composição das dependências
│   │   │   ├── Features/RequestMigration             endpoint do caso de uso
│   │   │   ├── DependencyInjection/Features          registro do que é de cada feature
│   │   │   └── Extensions                            AddOnboarding: banco, mensageria, repositórios e features
│   │   ├── LivreWatt.Onboarding.Application          casos de uso
│   │   │   └── Features/RequestMigration             handlers do pedido e do evento
│   │   ├── LivreWatt.Onboarding.Domain               regras de negócio, sem dependências
│   │   │   ├── Aggregates/MigrationRequestAggregate  agregado e interface do repositório
│   │   │   ├── Exceptions                            DomainException
│   │   │   └── UnitOfWork                            IUnitOfWork
│   │   ├── LivreWatt.Onboarding.Infra.Data           persistência (EF Core)
│   │   │   ├── Context                               DbContext e UnitOfWork
│   │   │   ├── Configurations                        mapeamento, uma pasta por agregado
│   │   │   ├── Repositories                          Repository genérico
│   │   │   ├── Features/RequestMigration             repositórios da feature
│   │   │   └── Migrations
│   │   └── LivreWatt.Onboarding.IntegrationEvents    contratos públicos (eventos)
│   └── test
│       ├── LivreWatt.Onboarding.Tests              testes unitários do domínio
│       └── LivreWatt.Onboarding.IntegrationTests   fluxo completo com SQL Server e RabbitMQ em containers
├── docker-compose.yml  infraestrutura local
└── global.json         fixa o SDK do .NET 10
```

**Quem conhece quem.** O Domain não depende de ninguém. A Application depende do Domain e dos eventos de integração. A Infra.Data depende só do Domain. A Api é a única que enxerga todas as camadas, e por isso é ela quem monta o grafo de dependências.

As pastas `metering/`, `invoicing/`, `insights/` e `web/` entram nas próximas fases.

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

# subir RabbitMQ, SQL Server e MongoDB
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

Suba a API e o gateway, cada um em um terminal, e faça um pedido de migração pelo gateway (porta 5000):

```bash
dotnet run --project onboarding/src/LivreWatt.Onboarding.Api
dotnet run --project api-gateway/src/LivreWatt.ApiGateway

curl -i -X POST http://localhost:5000/onboarding/migrations \
  -H "Content-Type: application/json" \
  -d '{"consumerUnitCode":"UC-001","migrationDate":"2027-06-30"}'

# registrar o acordo comercial da unidade (volume em MW médio, preço em R$/MWh)
curl -i -X POST http://localhost:5000/onboarding/commercial-agreements \
  -H "Content-Type: application/json" \
  -d '{"consumerUnitCode":"UC-001","startDate":"2027-07-01","endDate":"2028-06-30","contractedAverageMw":1.5,"pricePerMwh":250}'
```

A resposta é `201 Created` com o id do pedido. Com menos de 90 dias de antecedência, ou com uma unidade que já tem pedido, a resposta é `400` com o motivo. No log da API aparece o recebimento do evento, e repetir a mesma mensagem não gera novo processamento.

## 🗺 Roadmap

| Fase | Entrega | Status |
|---|---|---|
| 1. Fundação | Estrutura, Docker Compose, CI, gateway e mensageria | ✅ concluída |
| 2. Consumidores | Migração, acordos comerciais e primeira tela | 🚧 em andamento (pedido de migração e acordo comercial prontos) |
| 3. Medição | Simulador e importação idempotente | ⏳ |
| 4. Faturamento | Apuração e fatura mensal | ⏳ |
| 5. Relatórios | Projeções no MongoDB e painel | ⏳ |
| 6. Acabamento | Login, rastreamento e Dockerfiles | ⏳ |