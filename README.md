# Responda Rápido

Jogo de perguntas para uma tela anfitriã e celulares conectados à mesma rede local. A tela anfitriã só mostra o jogo, sem botões. Os jogadores entram pelo QR code, e quem entra primeiro lidera a sala: escolhe as perguntas e começa a partida pelo celular.

## Requisitos

- .NET SDK 10 e Node.js 20 ou mais recente, ou só o Docker
- Celulares e computador anfitrião na mesma rede local

## Jogar

```bash
cd RespondaRapido
dotnet run
```

O `dotnet run` também instala as dependências e monta as telas. Na primeira vez isso leva mais tempo; depois, cada etapa só roda se os arquivos dela mudaram.

Abra `http://localhost:5078` na tela grande (o navegador abre sozinho quando há área de trabalho) e use o QR code nos celulares. Todos precisam estar na mesma rede; libere a porta 5078 no firewall se for preciso.

Para usar outra porta: `dotnet run --urls http://0.0.0.0:7000`. O navegador e o QR code acompanham.

### Por SSH

O terminal mostra o endereço para abrir na tela grande. Para o jogo continuar rodando se a conexão cair, use o Zellij (ou o `tmux`), ou suba pelo Docker:

```bash
zellij attach --create jogo   # abre ou retoma a sessão
dotnet run
```

Para sair e deixar rodando: `Ctrl+O`, depois `D`.

## Docker

Não precisa de .NET nem de Node na máquina. Na raiz do repositório:

```bash
docker compose up -d --build   # sobe; repita depois de um git pull para atualizar
docker compose logs -f         # acompanha
docker compose down            # para
```

O jogo fica rodando em segundo plano e volta sozinho se a máquina reiniciar (desde que o Docker inicie com ela).

Na tela grande, abra `http://IP-DA-MAQUINA:5078`. **Não use `localhost`**: de dentro do contêiner não dá para descobrir o IP da máquina, e o QR code sairia errado. Se precisar abrir por `localhost`, informe o IP:

```bash
IP=192.168.0.10 docker compose up -d --build
```

Para usar outra porta: `PORTA=7000 docker compose up -d --build`. Para não digitar sempre, grave `IP=...` e `PORTA=...` em um arquivo `.env` ao lado do `compose.yaml`. As outras opções de [Configuração](#configuração) vão em `environment`, no `compose.yaml`.

## Desenvolvimento

Para ver mudanças nas telas sem recompilar, use dois terminais:

```bash
cd RespondaRapido/client && npm run dev                                # terminal 1
cd RespondaRapido && dotnet run --launch-profile Vite -p:SkipClient=true   # terminal 2
```

Nesse modo a tela grande fica em `http://localhost:5173` e os celulares usam a porta 5173.

## Como a partida anda

1. **Sala**: os jogadores entram pelo QR code; quem entrou primeiro (com a coroa) escolhe o módulo de perguntas, os temas e começa.
2. **Contagem**: 5, 4, 3, 2, 1.
3. **Pergunta**: cada jogador acende na tela quando responde. Fecha quando todos os conectados respondem ou quando o tempo acaba.
4. **Suspense**: as luzes apagam, os rostos voam para a alternativa que cada um escolheu e o refletor passeia entre elas. O servidor ainda não enviou a resposta certa a ninguém.
5. **Revelação**: a resposta certa acende e a tela mostra quem acertou.
6. **Placar**: começa na ordem anterior, soma os prêmios ou os tempos e reposiciona os jogadores. Depois segue sozinho para a próxima pergunta.

Na revelação e no placar, quem lidera pode pular a espera pelo celular. Depois da última pergunta vem a tela dos vencedores, e "Nova partida", também no celular de quem lidera, volta à sala com quem continua conectado.

Na sala, cada um pode trocar de personagem pelo celular, combinando 12 formas e 12 cores. Dois jogadores não podem usar a mesma combinação.

Quem lidera também pode cancelar durante a contagem e, com a partida em andamento, tocar em "•••", no alto da tela:

- **Reiniciar**: volta à sala com tudo zerado, e quem ficou de fora pode entrar.
- **Encerrar agora**: mostra os vencedores com os pontos até ali. A pergunta sem resultado não conta. Aparece depois do primeiro resultado.

Se quem lidera cair, a próxima pessoa que entrou assume até a primeira voltar.

A classificação é por quantidade de acertos; o desempate depende do módulo (abaixo). Quem empata nos dois divide a posição e a seguinte é pulada (1º, 2º, 2º, 4º). No final, a tela destaca quem venceu e mostra ao lado, em segundo plano, quem foi melhor no critério de desempate: o jogador mais rico ou o mais rápido.

Quem perde a conexão pode voltar sempre, com o mesmo saldo e os mesmos acertos, e só perde as perguntas que não conseguiu responder. O celular tenta voltar sozinho; numa aba nova, aparece o botão "Voltar como…". Enquanto a pessoa está fora, a partida não espera por ela. A sessão vale enquanto o servidor estiver em execução.

## Módulos de perguntas

Cada arquivo CSV da pasta `RespondaRapido/perguntas` é um módulo, com o nome do arquivo. Para criar outro, coloque o arquivo lá e reinicie o jogo. As colunas do arquivo definem as regras:

| | Com a coluna `DIFI` | Sem a coluna `DIFI` |
|---|---|---|
| Exemplo | Show do Milhão | Trivia Murder Party |
| Perguntas por partida | 16, cada vez mais difíceis | quem lidera escolhe, de 5 a 50 |
| Valor | de R$ 1 mil a R$ 1 milhão | não tem |
| Desempate | mais dinheiro | menor tempo somado de resposta |

No desempate por tempo, toda resposta conta, certa ou errada, em décimos de segundo. Pergunta sem resposta soma o prazo inteiro, para que ficar parado não seja vantagem.

O arquivo deve estar em UTF-8, separado por `;` ou `,`, com cabeçalho. A ordem das colunas não importa:

- `PERGUNTA`, `RESP1`, `RESP2`, `RESP3`, `RESP4`: textos.
- `CERTA`: de 1 a 4.
- `DIFI` (opcional): A, B, C ou D, da mais fácil à mais difícil.
- `MATERIA` (opcional): o tema. Sem ela, o jogo não oferece escolha de temas. As letras C, G, H, I, M, P e V viram Ciências, Geografia, História, Inglês, Matemática, Português e Variedades.

Linhas com problema são ignoradas, e o terminal mostra quantas foram ao iniciar. `Trivia Murder Party.csv` não vai para o repositório, que é público: copie o arquivo para a pasta em cada máquina.

## Som

Os efeitos são sintetizados pelo próprio navegador (`client/src/host/sound.js`), sem arquivos nem licenças de terceiros. Só a tela grande toca som. Se o navegador bloquear o áudio, a tela pede um clique em qualquer lugar. Para nunca precisar dele, permita som automático para o endereço do jogo nas configurações do site, no navegador.

## Configuração

Quem lidera ajusta os tempos na sala, em "Tempos"; o ajuste vale até o servidor fechar. Os valores iniciais vêm do arquivo de configuração.

As opções ficam na seção `Quiz` de `RespondaRapido/appsettings.json` e podem ser definidas por variáveis de ambiente `Quiz__...`.

- `Quiz__CountdownSeconds`: contagem antes da primeira pergunta (padrão 5).
- `Quiz__AnswerSeconds`: duração da pergunta (padrão 20 segundos).
- `Quiz__SuspenseSeconds`: duração do suspense entre a última resposta e a revelação (padrão 5).
- `Quiz__RevealSeconds`: quanto tempo a resposta certa fica na tela antes do placar (padrão 6).
- `Quiz__RankingSeconds`: quanto tempo o placar fica na tela antes da próxima pergunta (padrão 8, mínimo 5).
- `Quiz__JoinHost`: IP ou nome usado no link e no QR code dos celulares. Vazio, o servidor detecta o endereço da rede local; preencha se ele escolher a interface errada (VPN, WSL etc.).
- `Quiz__DisconnectSeconds`: quanto tempo um celular pode ficar sem dar sinal antes de a pergunta deixar de esperar por ele (padrão 12).
- `Quiz__QuestionsFolder`: pasta dos módulos de perguntas (padrão `perguntas`, relativa ao diretório do servidor).
- `Quiz__QuestionCount`: quantidade inicial nos módulos em que quem lidera escolhe (padrão 10).
- `Quiz__LobbyNameMinLength` e `Quiz__LobbyNameMaxLength`: limites de tamanho do nome.
- `Quiz__OpenBrowserOnStart`: abre o endereço configurado quando o servidor inicia.
- `Quiz__BrowserUrl`: força outro endereço para abrir no navegador. Vazio (padrão), usa a porta em que o servidor está escutando.

No Show do Milhão, a escada de 16 perguntas usa o nível A nas cinco primeiras, B nas cinco seguintes, C nas cinco seguintes e D na pergunta de R$ 1 milhão.

## Organização

- `Domain/Match.cs`: regras, fases, pontuação e ordem do placar, sem rede nem relógio próprio.
- `Domain/GamePolicies.cs`: escada de valores, pontuação e seleção de perguntas, todos substituíveis por interfaces.
- `Infrastructure/GameSession.cs`: conexões WebSocket, validação das mensagens e envio do estado.
- `Infrastructure/CsvQuestionCatalog.cs`: leitura e validação dos módulos de perguntas.
- `client/src/host`, `client/src/player`, `client/src/shared`: tela grande, celulares e partes comuns (React + Motion).
- `RespondaRapido.Tests`: testes das regras. Rode com `dotnet test RespondaRapido.Tests`.

A sala e os jogadores existem apenas enquanto o processo está em execução. Recarregar a página do celular retoma a sessão; reiniciar o servidor, não.