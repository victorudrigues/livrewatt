# 0007. Sessão encerrada no Keycloak cai no gateway (back-channel logout)

- Estado: Aceita
- Data: 2026-12-18

## Contexto

O gateway guarda a sessão num cookie cifrado, com os tokens dentro (ADR 0002). Quando a sessão
termina no Keycloak (o administrador derruba o usuário, o usuário é desativado, sai por outro
cliente), o cookie continuava valendo. A sessão local só caía quando o access token vencia e a
renovação falhava: até 5 minutos nas chamadas de API e até 30 minutos no `/bff/user`, que
seguia dizendo ao front que o usuário estava logado.

## Decisão

- O realm registra `backchannel.logout.url` no cliente do gateway. Ao encerrar uma sessão, o
  Keycloak faz um POST servidor a servidor para `/bff/backchannel-logout` com um logout token
  assinado (OpenID Connect Back-Channel Logout 1.0).
- O gateway valida o token como um ID token (assinatura do realm, só RS256, emissor, audiência
  igual ao próprio cliente, validade) e confere as regras próprias do logout token: o evento
  `http://schemas.openid.net/event/backchannel-logout`, `sid` ou `sub` presente e nenhum
  `nonce`. Token inválido recebe 400 e não derruba ninguém. A resposta vai com
  `Cache-Control: no-store`.
- O `sid` vai para uma lista de sessões encerradas, com a hora do encerramento, guardada pelo
  tempo máximo de uma sessão no Keycloak (10 horas). Só com `sub`, a chave é o usuário. Nos dois
  casos cai só o cookie emitido até a hora anotada (o mesmo corte do not-before do Keycloak).
- A cada requisição, o cookie é conferido contra essa lista (`OnValidatePrincipal`). Sessão
  encerrada: o principal é rejeitado e o cookie é apagado.
- O endereço vem do ambiente (`LIVREWATT_GATEWAY_BACKCHANNEL_LOGOUT_URL`). No compose o padrão
  é `http://gateway:8080/bff/backchannel-logout`; com o gateway no `dotnet run`, o Keycloak
  no Docker usa `host.docker.internal`.

## Alternativas descartadas

- **Sessões guardadas no servidor (ticket store) e apagadas no logout.** Resolve, mas
  troca o cookie autossuficiente por um armazenamento que precisa sobreviver a restart e ser
  compartilhado entre instâncias. A lista de encerradas é menor e só precisa durar uma sessão.
- **Access token mais curto.** Diminui a janela sem fechá-la, e multiplica as renovações.
- **Front-channel logout.** Depende do navegador do usuário estar aberto e carregar um iframe
  de outra origem, o que a CSP (`frame-ancestors 'none'`) e os bloqueios de cookie de terceiros
  impedem.

## Consequências

- A lista fica em `IDistributedCache` em memória. Com mais de uma instância do gateway, ela
  precisa ir para um cache compartilhado (Redis): o aviso chega a uma instância só. Um restart
  apaga a lista; a sessão encerrada volta a cair só quando a renovação do token falhar.
- O Keycloak precisa alcançar o gateway pela rede interna. Em produção o endereço é o
  interno, não o público.
- Quem já tinha o realm importado precisa recriar o container do Keycloak para a mudança
  valer.
- Troca de senha pelo administrador não encerra a sessão. Verificado no Keycloak 26.7.5: depois
  do `reset-password` pela API de admin, a sessão do usuário continuou ativa e o gateway seguiu
  respondendo 200. Para derrubar o acesso, o administrador usa "Sign out" nas sessões do
  usuário, e aí o aviso chega ao gateway.
- **Correção (2026-12-21).** A primeira versão barrava qualquer cookie com um `sid` da lista. O
  Keycloak 26.7.5 reaproveitou o mesmo `sid` num login novo no mesmo navegador, depois de o
  administrador encerrar a sessão (visto no E2E: o id antigo voltou na sessão nova). A pessoa
  digitava senha e código, e o gateway a devolvia à entrada por até 10 horas. O corte por hora de
  emissão vale agora também para o `sid`. Um login novo no mesmo segundo do encerramento ainda
  cairia, o que na prática não acontece, porque o login exige senha e código.
- Se o gateway passar a guardar sessões no servidor (alternativa descartada acima), o logout
  apaga o registro e o problema do `sid` repetido deixa de existir. Vale rever junto com o Redis.
