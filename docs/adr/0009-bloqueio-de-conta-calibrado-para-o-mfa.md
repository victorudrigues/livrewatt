# 0009. Bloqueio de conta calibrado para o MFA e login só pelo nome de usuário

- Estado: Aceita
- Data: 2026-12-21

## Contexto

O realm bloqueava a conta por algum tempo depois de 5 falhas seguidas. O bloqueio é temporário, e
a espera cresce 60 s a cada rodada, até 15 min. Esse limite foi escolhido quando só a senha protegia
a conta.

Com o segundo fator obrigatório (ADR 0008), acertar a senha não basta para entrar. O risco que
sobra no bloqueio é o inverso: alguém errar a senha de propósito para travar a conta de outra pessoa.
A documentação do Keycloak aponta esse ponto fraco da própria detecção de força bruta, e o NIST
SP 800-63B fixa só o teto de 100 falhas seguidas, deixando cada sistema escolher um limite menor.

Para travar uma conta, basta saber o identificador que o formulário aceita. O Keycloak aceita, por
padrão, o nome de usuário ou o e-mail, e e-mails corporativos seguem um padrão fácil de adivinhar.

## Decisão

- **10 falhas** antes do bloqueio (`failureFactor`), em vez de 5. O restante continua como estava:
  bloqueio temporário, espera crescente até 15 min, contador zerado depois de 12 h sem falhas e
  espera de 60 s quando duas falhas chegam com menos de 1 s entre elas.
- **Login só pelo nome de usuário** (`loginWithEmailAllowed=false`). O e-mail continua no cadastro,
  mas não serve para entrar.

## Alternativas descartadas

- **Manter 5 falhas.** Com o MFA, um limite baixo protege pouco a mais e facilita travar a conta
  dos outros.
- **Subir para perto de 100.** Seria permitido pelo NIST, mas daria muitas tentativas a quem já tem
  a senha de outro serviço e tenta adivinhar também o código. Com 10, cada código de 6 dígitos ainda
  tem só 10 chances antes da primeira espera.
- **Bloqueio permanente**, liberado pelo administrador. Transforma cada ataque em chamado de suporte
  e deixa a pessoa sem acesso até alguém agir.

## Consequências

- A tela de login pede "Usuário", não mais "Usuário ou e-mail". Quem só sabe o e-mail precisa saber
  o nome de usuário.
- Um ataque contra uma conta conhecida leva mais tentativas até travá-la, e a conta volta sozinha
  depois da espera.
- O valor de 10 é uma escolha de calibração, não um número de norma. Pode mudar quando houver
  monitoramento (ADR 0006) mostrando o padrão real de falhas.
- O limite por IP na borda continua pendente (Fase 3). É ele que segura quem tenta muitas contas
  diferentes, poucas vezes cada uma.
