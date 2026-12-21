# Registros de decisão de arquitetura (ADR)

Cada arquivo registra uma decisão: o contexto, o que foi decidido, as alternativas
descartadas e as consequências. Uma decisão substituída não é apagada: ganha o estado
"Substituída por" e um novo ADR é criado.

| # | Decisão | Estado |
|---|---|---|
| [0001](0001-autor-das-mudancas-no-dominio.md) | O autor de cada mudança é parte do fato de negócio | Aceita |
| [0002](0002-gateway-como-bff.md) | Gateway como BFF: tokens no servidor, navegador só com cookie | Aceita |
| [0003](0003-ambiente-local-com-docker-compose.md) | Ambiente local inteiro com docker compose | Aceita |
| [0004](0004-portoes-de-qualidade-no-ci.md) | Portões de qualidade no CI | Aceita |
| [0005](0005-tela-de-entrada-e-tema-do-keycloak.md) | Tela de entrada no app, usuário e senha só no Keycloak | Aceita |
| [0006](0006-endurecimento-e-prontidao-para-producao.md) | Endurecimento do ambiente local e o que falta para produção | Aceita |
| [0007](0007-encerramento-da-sessao-pelo-keycloak.md) | Sessão encerrada no Keycloak cai no gateway (back-channel logout) | Aceita |
| [0008](0008-segundo-fator-obrigatorio-no-login.md) | Segundo fator obrigatório no login e troca de senha que encerra as outras sessões | Aceita |
| [0009](0009-bloqueio-de-conta-calibrado-para-o-mfa.md) | Bloqueio de conta calibrado para o MFA e login só pelo nome de usuário | Aceita |
