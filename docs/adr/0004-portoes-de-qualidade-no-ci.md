# 0004. Portões de qualidade no CI

- Estado: Aceita
- Data: 2026-12-17

## Contexto

As regras de segurança do projeto dependiam de alguém lembrar delas: declarar a política em
cada endpoint novo, olhar os avisos de vulnerabilidade do NuGet, não commitar segredo. Uma
vulnerabilidade transitiva (`Microsoft.Bcl.Cryptography`) já tinha passado só como aviso.

## Decisão

O CI bloqueia o merge quando:

- **Endpoint sem política.** Os testes de integração leem os endpoints mapeados e falham se
  algum não declara política nem é público de propósito, ou se a matriz de autorização não
  cobre todos eles. A política de fallback só exige login, então sem esse teste um endpoint
  novo ficaria aberto para o perfil leitura.
- **Pacote vulnerável.** O `Directory.Build.props` liga a auditoria do NuGet também para os
  transitivos e transforma severidade moderada, alta e crítica em erro de build. Baixa fica
  como aviso.
- **Segredo no repositório.** O gitleaks varre o histórico inteiro, só com as regras padrão,
  sem exceções; o histórico atual, `.env.example` incluído, passa limpo.
  Uma exceção só entra com um falso positivo concreto e a justificativa ao lado.
- **Front quebrado ou vulnerável.** Build, testes unitários e `npm audit` das dependências
  que vão para o navegador.
- **Sistema não sobe.** O compose sobe tudo no runner; o job confere que o Onboarding migrou o
  banco e respondeu, que o gateway serve o front e que o login aponta para o Keycloak público.

## Alternativas descartadas

- **`dotnet list package --vulnerable` num passo separado.** Mostra a mesma informação, mas
  só no CI; com a auditoria no build, o desenvolvedor vê o erro na própria máquina.
- **Bloquear também severidade baixa.** Travaria o trabalho por riscos que quase nunca se
  aplicam ao uso real do pacote.
- **`gitleaks-action`.** Precisa de permissão para comentar no PR; a imagem oficial roda com
  o token só de leitura que o workflow já usa.

## Consequências

- Uma vulnerabilidade publicada depois pode deixar vermelho um build que passava. É o
  comportamento desejado: a correção é atualizar o pacote ou, se não houver correção,
  registrar a exceção com justificativa.
- O job do sistema leva alguns minutos por causa das imagens do SQL Server e do Keycloak.
