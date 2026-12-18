# 0001. O autor de cada mudança é parte do fato de negócio

- Estado: Aceita
- Data: 2026-12-17

## Contexto

O histórico do pedido de migração registrava de qual estado para qual, quando e por quê,
mas não quem. Um pedido passa por várias pessoas (o operador valida, o gestor cancela), e
a auditoria precisa de todas elas, não só da última.

## Decisão

- O domínio recebe o autor (`Actor`) em cada transição e na criação. Cada linha do
  histórico guarda `ChangedById` (o `sub` do token, estável) e `ChangedByName` (o nome no
  momento da ação). O acordo comercial guarda quem o registrou.
- A aplicação obtém o autor por `ICurrentUser`; a API o lê do token já validado. Sem
  usuário autenticado, o caso de uso falha em vez de gravar um autor genérico.
- Linhas anteriores a esta decisão recebem o autor `sistema`.

## Alternativas descartadas

- **Colunas de auditoria preenchidas na infraestrutura** (`CreatedBy`, `LastUpdatedBy`
  gravadas pelo repositório). Registram o último alterador da linha e perdem quem fez cada
  passo; e, por ficarem fora do domínio, podem ser esquecidas sem que o compilador avise.
- **Gravar só o id e buscar o nome no provedor de identidade.** Exige consultar o Keycloak
  para exibir o histórico, ou manter uma réplica de usuários por eventos, que o Keycloak
  não publica sem extensão própria.

## Consequências

- O compilador obriga a informar o autor em toda criação e transição.
- O nome é uma foto: se o usuário mudar de nome, o histórico mostra o nome da época, o
  que é o comportamento esperado de uma trilha de auditoria.
- O nome do usuário passa a ser dado pessoal guardado pelo serviço; entra no inventário
  de dados da LGPD.
