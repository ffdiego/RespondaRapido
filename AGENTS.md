# Aplicação de perguntas e respostas

## Objetivo

Criar uma aplicação social de perguntas e respostas para uma tela grande. Os jogadores participam pelo celular; a tela grande apresenta a partida e seus resultados. A tela grande é o centro da experiência: dinâmica, com suspense e movimento.

Este arquivo registra a intenção e as decisões já conhecidas. Não invente regras de jogo para preencher lacunas: converse com o usuário antes de definir mecânicas que alterem a experiência.

## Direção visual

Palco de programa de auditório: cor viva, poucos elementos, tudo legível do fundo da sala. As cores ficam em `client/src/shared/base.css`.

- Luzes acesas: azul-cobalto `#2a3be0`. No suspense as luzes apagam: `#080b2e`.
- Amarelo `#ffd32a` para ação e destaque; verde `#19cf83` e vermelho `#ff5468` só para certo e errado.
- Cada jogador tem uma cor e uma forma (identidade) e um rosto (a expressão é o estado: pensando, travado, tenso, feliz, triste). As formas têm traço de desenho à mão, em `client/src/shared/shapes.js`.
- Os sons são sintetizados em `client/src/host/sound.js`, sem arquivos de terceiros, e só tocam na tela grande.
- Tipografia Archivo variável, embutida no projeto: larga nos títulos, condensada em perguntas longas. O jogo não depende de internet.
- Na tela grande, `1rem` vale 1% da largura de um palco 16:9; use `rem` para tudo escalar junto.
- Toda animação deriva do estado enviado pelo servidor; a tela grande nunca sabe a resposta certa antes da fase `Reveal`.

## Arquitetura inicial sugerida

Discuta a arquitetura com o usuário antes de criar uma estrutura extensa. Como ponto de partida, prefira:

- uma aplicação anfitriã para a tela grande;
- uma interface web móvel servida localmente pelo anfitrião;
- comunicação em tempo real pela rede local;
- estado da partida e pontuação calculados e validados pelo servidor;
- configurações tipadas carregadas de `appsettings.json` e variáveis de ambiente, com uma seção e prefixo próprios do quiz.

Prefira por .NET 10, C#, ASP.NET Core/WebSockets. Reavalie se essa combinação serve ao quiz;

## Regras de integridade

- O servidor é a autoridade para jogadores conectados, fase da partida, respostas aceitas, pontuação e encerramento de cada pergunta.
- Não confie no cliente móvel para informar pontuação, validar prazo ou escolher qual resposta é correta.
- Evite enviar a resposta correta aos celulares antes de a pergunta ser encerrada, caso a mecânica aprovada tenha respostas secretas.
- Valide tamanho e formato de nomes, respostas e mensagens recebidas.
- O celular é identificado por uma credencial secreta criada pelo servidor e guardada no navegador. Ela nunca vai para a tela grande nem para outros jogadores.

## Decisões já combinadas

- As perguntas vêm em módulos: cada CSV de `RespondaRapido/perguntas` é um, e quem lidera escolhe na sala. Com a coluna de dificuldade, vale a escada do Show do Milhão; sem ela, não há valor e quem lidera escolhe a quantidade.
- A escada do módulo Show do Milhão imita o programa, inclusive a última pergunta de R$ 1 milhão. Não suavize.
- Quem cai pode voltar sempre, em qualquer fase; só perde as perguntas que não conseguiu responder.
- A classificação é por acertos. No Show do Milhão o dinheiro desempata; nos módulos sem dificuldade, o menor tempo somado de resposta (hipótese: sem resposta, soma o prazo inteiro). Empate nos dois divide a posição e pula a seguinte (1, 2, 2, 4).
- O placar sempre mostra a quantidade de acertos e o critério de desempate (dinheiro ou tempo).
- O final destaca quem venceu (mais acertos, com o desempate do módulo). Ao lado, com menos destaque, "Jogador mais rico" ou, em empate de dinheiro, "Jogadores mais ricos", com o total. Nos módulos por tempo, "Jogador mais rápido".
- A tela grande só mostra, sem botões. Quem entrou primeiro lidera: escolhe temas e tempos, começa, pula esperas e abre nova partida pelo celular. Se cair, a próxima pessoa assume até a primeira voltar.
- Quem lidera pode cancelar na contagem e, durante a partida, reiniciar (volta à sala, zerado) ou encerrar (final com os pontos até ali; a pergunta sem resultado não conta).
- Na sala, cada jogador escolhe forma e cor do personagem. A combinação não se repete; a cor sozinha pode.
- Uma contagem de 5 segundos antecede a primeira pergunta; daí em diante a partida avança sozinha até o final.
- Os tempos são configuráveis na sala e em `appsettings.json`.

## Decisões que ainda precisam ser combinadas

Antes de fixar a mecânica, alinhe com o usuário:

- alternativas, respostas livres ou ambos;
- temporizador e comportamento para quem não responde;
- equipes e quantidade de rodadas;
- se jogadores novos podem entrar depois do início (hoje, não);
- se o app será apenas para rede local ou também para partidas pela internet;
- quais informações aparecem nos celulares antes, durante e depois de cada resposta.

Se alguma decisão não for necessária para uma etapa independente, avance com uma implementação pequena e reversível e deixe a hipótese documentada.

## Estilo de implementação

- Prefira componentes pequenos e nomes explícitos; mantenha a interface móvel simples e rápida.
- Preserve a compatibilidade com Windows e Linux quando a escolha técnica permitir.
- Mantenha o projeto construível sem a instalação do jogo original ou acesso ao Ghidra.
- Atualize o README desta pasta com comandos de execução e configuração assim que houver um projeto executável.
