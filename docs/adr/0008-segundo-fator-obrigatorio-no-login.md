# 0008. Segundo fator obrigatório no login e troca de senha que encerra as outras sessões

- Estado: Aceita
- Data: 2026-12-18

## Contexto

O login do back-office pedia só usuário e senha. Contra senha vazada ou reaproveitada de outro
serviço, que é o ataque mais comum a contas, o bloqueio por força bruta (5 falhas, ADR 0006) não
ajuda: o atacante acerta na primeira tentativa. O guia da OWASP sobre credential stuffing aponta o
segundo fator como a defesa mais eficaz contra esse tipo de ataque.

A revisão de segurança também mostrou que redefinir a senha pelo console do Keycloak não encerra
a sessão que já está aberta (verificado no 26.7.5). A regra operacional do
`identity/keycloak/README.md` (clicar em *Sign out* depois da redefinição) resolve, mas depende de
alguém lembrar.

## Decisão

**TOTP obrigatório para todo usuário.** O realm usa um fluxo de login próprio,
`livrewatt browser`: uma sessão SSO válida (cookie do Keycloak) ou senha seguida de código TOTP.
Os dois passos são `REQUIRED`, e não `CONDITIONAL`. Quem ainda não tem autenticador é obrigado a
cadastrar um no primeiro login, e quem apagar o próprio autenticador cadastra outro no login
seguinte. No fluxo condicional, que é o padrão do Keycloak, um usuário sem autenticador entraria
só com a senha.

Política: TOTP de 6 dígitos, 30 segundos e HMAC-SHA1, que é o que os aplicativos autenticadores
comuns aceitam. Uma janela de tolerância (o código do intervalo anterior ou do seguinte), e
nenhum código vale duas vezes (`otpPolicyCodeReusable=false`).

**Usuários de teste com autenticador já cadastrado.** A semente vem de
`KEYCLOAK_DEV_OTP_SECRET` no `.env`, pelo mesmo mecanismo de `${VARIÁVEL}` da senha. O E2E calcula
o código com `web/e2e/totp.mjs` e passa pelo segundo fator de verdade, em vez de um usuário isento
que deixaria o fluxo real sem teste.

**"Sair dos outros dispositivos" já vem marcado.** O tema sobrescreve `password-commons.ftl` do
tema base só para marcar essa caixa. Ela aparece ao trocar a senha e ao cadastrar o autenticador.
Marcada, a troca encerra as outras sessões no Keycloak, e o back-channel logout (ADR 0007) derruba o
cookie delas no gateway. Isso muda a regra operacional de redefinição de senha: o administrador
redefine com *Temporary* ligado, e o próximo login da pessoa exige uma senha nova e encerra as
outras sessões.

## Alternativas descartadas

- **Fluxo padrão com o OTP condicional** e o cadastro do TOTP como ação padrão para usuário novo.
  O segundo fator ficaria opcional na prática: valeria só para quem tem autenticador, e apagá-lo no
  console da conta desligaria o MFA.
- **Usuários de teste isentos de MFA**, por um perfil marcado no fluxo condicional. O E2E
  continuaria entrando só com senha, e nada provaria que o fluxo exige o código.
- **Encerrar as sessões automaticamente a cada redefinição feita pelo administrador.** Exige uma
  extensão em Java no Keycloak (event listener) para manter e atualizar a cada versão. A caixa
  marcada mais a regra de *Sign out* cobrem o caso com configuração.
- **Copiar o template inteiro da troca de senha.** Basta sobrescrever a macro de
  `password-commons.ftl`, que tem uma linha diferente do original.

## Consequências

- Todo login sem sessão SSO pede o código. Quem entra à mão no ambiente local cadastra a chave de
  `node web/e2e/totp.mjs --chave` num aplicativo autenticador ou usa o código que o script mostra.
- O `.env` ganha `KEYCLOAK_DEV_OTP_SECRET`. Quem já tem um `.env` precisa acrescentar a variável.
- O E2E contra o sistema real fica mais lento: um segundo login do mesmo usuário espera o próximo
  intervalo de 30 segundos, porque o código não pode ser reaproveitado.
- Falhas no código contam para o bloqueio por força bruta, como as falhas de senha.
- A sessão aberta por quem roubou a senha continua viva até o dono da conta entrar e trocar a
  senha. Quando a redefinição for por suspeita de acesso indevido, o *Sign out* imediato continua
  obrigatório.
- Ao atualizar o Keycloak, `password-commons.ftl` precisa ser comparado com o do tema base da nova
  versão.
- Ficam para depois: recuperação de senha por e-mail, que exige SMTP; limite de tentativas por IP
  na borda (Fase 3); e códigos de recuperação para quem perder o celular. Hoje, quem perde o
  celular pede ao administrador que apague o autenticador para cadastrar outro.
