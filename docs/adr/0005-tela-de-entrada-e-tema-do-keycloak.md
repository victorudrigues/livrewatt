# 0005. Tela de entrada no app, usuário e senha só no Keycloak

- Estado: Aceita
- Data: 2026-12-17

## Contexto

A tela de entrada ganhou uma transição: ao clicar em Entrar, as etapas do pedido deslizam
para a esquerda e um formulário de usuário e senha aparece. O jeito mais curto de fazer isso
seria desenhar o formulário no Angular e mandar a senha ao Keycloak. Isso exige o fluxo de
senha do OAuth (*Resource Owner Password Credentials*), que o RFC 10017 proíbe para aplicações
de navegador, e faria a senha passar pelo código do app, desmentindo a frase da própria tela:
"O LivreWatt nunca vê a sua senha".

## Decisão

- A animação acontece no Angular. Quando ela termina, o navegador vai para `/bff/login` e o
  gateway segue o fluxo de sempre (Authorization Code com PKCE e PAR).
- O formulário é a página de login do Keycloak com o tema `livrewatt`, que começa no mesmo
  quadro em que a animação termina: fundo âmbar e a folha com usuário e senha. Para quem usa,
  é uma tela só.
- O tema herda as páginas do tema `base` e troca o visual e alguns textos. Páginas que o
  projeto não usa hoje (troca de senha, segundo fator) continuam funcionando com o mesmo visual.
- Quem pede menos movimento no sistema vai direto para a página de acesso, sem animação.

## Alternativas descartadas

- **Formulário no Angular com o fluxo de senha.** Proibido pelo RFC 10017, põe a senha no app e
  deixa de fora as telas interativas do Keycloak, como segundo fator e troca de senha.
- **Keycloak dentro de um iframe no modal.** O Keycloak bloqueia o enquadramento por padrão
  (`frame-ancestors`), e abrir essa porta expõe a página de login a clickjacking.
- **Tema `keycloak.v2` com CSS por cima.** Menos arquivos, mas o visual dependeria das classes
  do PatternFly, que mudam entre versões do Keycloak.

## Consequências

- O tema é mais uma peça a manter: atualizações do Keycloak podem mudar os templates do
  `base`. Como o tema só troca classes e mensagens, sem reescrever templates, o risco é baixo.
- A continuidade visual depende de o app e o tema usarem as mesmas cores; os valores estão
  repetidos nos dois CSS, com um comentário apontando um para o outro.
