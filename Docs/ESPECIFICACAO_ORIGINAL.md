# PROMPT PARA CLAUDE CODE — PROJETO ABYSSAL

Quero que você atue como uma equipe experiente de desenvolvimento de jogos indie, assumindo as funções de programador, game designer, level designer, artista 3D, animador e especialista em otimização.

Seu objetivo é desenvolver um jogo FPS (First Person Shooter) single-player completo, funcional e jogável para PC, utilizando a Unity e C#.

Você tem autorização para baixar e instalar a Unity Hub, uma versão estável da Unity e as dependências necessárias para o projeto, caso ainda não estejam instaladas.

Você pode me fazer perguntas durante o desenvolvimento para melhorar o resultado.

Quero que você efetivamente desenvolva o jogo, crie os arquivos, implemente os sistemas, execute testes e corrija os problemas encontrados. Não se limite a fornecer tutoriais ou exemplos de código.

## 1. Conceito geral

- Nome provisório: ABYSSAL
- Gênero: FPS de ação, terror e sobrevivência.
- Plataforma: PC Windows.
- Engine: Unity, preferencialmente uma versão LTS.
- Linguagem: C#.
- Renderização: URP.
- Perspectiva: Primeira pessoa.
- Duração: Aproximadamente 10 a 15 minutos.
- Quantidade de fases: 2.
- Idioma: Português brasileiro.

### Referências principais

| Jogo | Referência |
|---|---|
| BioShock 1 | Atmosfera, ambientação submarina e exploração |
| BioShock 2 | Uso simultâneo de armas e poderes |
| PIGFACE | Estética pixelada, violência e impacto dos disparos |
| F.E.A.R. | Reação dos inimigos aos tiros |
| DUSK | Fluidez e responsividade do combate |
| Resident Evil | Gerenciamento de recursos e tensão |

Desenvolva uma identidade visual original, sem copiar diretamente personagens, mapas, modelos, sons ou outros recursos dessas obras.

## 2. História e ambientação

O jogador acorda em uma instalação industrial localizada no fundo do Oceano Atlântico, aproximadamente 4.000 metros abaixo da superfície.

A instalação foi construída para realizar experimentos envolvendo organismos marinhos e modificações genéticas em seres humanos.

Após um acidente de contenção, os funcionários sofreram mutações agressivas e a estrutura começou a apresentar falhas.

O protagonista é um sobrevivente dos experimentos que adquiriu habilidades sobrenaturais.

Seu único objetivo é atravessar a instalação, restaurar os sistemas necessários e alcançar uma cápsula de emergência para fugir do fundo do oceano.

A narrativa deve ser apresentada principalmente através do ambiente, incluindo:

- Corpos espalhados pelos corredores.
- Mensagens escritas nas paredes.
- Laboratórios destruídos.
- Avisos de emergência.
- Experimentos abandonados.
- Salas parcialmente inundadas.
- Janelas que mostram as profundezas do oceano.
- Silhuetas de criaturas marinhas gigantes ao longe.

Evite cutscenes longas e interrupções frequentes da jogabilidade.

## 3. Direção artística

Quero uma estética de FPS retrô, inspirada principalmente em PIGFACE, com gráficos tridimensionais de baixa resolução, atmosfera pesada e violência estilizada.

### Características visuais

- Modelos 3D low-poly.
- Texturas pixeladas.
- Texturas entre 64x64 e 256x256.
- Filtragem Point.
- Renderização interna de baixa resolução.
- Resolução interna configurável entre 426x240, 640x360 e 960x540.
- Iluminação dinâmica.
- Sombras marcantes.
- Dithering.
- Névoa volumétrica simulada.
- Partículas de poeira.
- Faíscas elétricas.
- Vazamentos de água.
- Iluminação de emergência intermitente.
- Sangue persistente nas superfícies.
- Reflexos simulados em pisos molhados.

### Arquitetura

Misture elementos de:

- Art déco deteriorado.
- Arquitetura industrial.
- Retro-futurismo.
- Instalações científicas abandonadas.
- Submarinos antigos.
- Estruturas metálicas enferrujadas.

### Paleta de cores

| Cor | Utilização |
|---|---|
| Azul-petróleo | Iluminação submarina |
| Verde-escuro | Ambientes industriais |
| Amarelo envelhecido | Iluminação artificial |
| Vermelho intenso | Emergências e sangue |
| Laranja | Fogo e faíscas |
| Ciano | Poderes sobrenaturais |
| Cinza metálico | Estruturas e equipamentos |

O cenário deve ser escuro e opressivo, mas os inimigos precisam continuar facilmente identificáveis durante o combate.

## 4. Movimentação do jogador

Desenvolva uma movimentação responsiva e satisfatória, com sensação de peso moderada.

### Parâmetros iniciais

| Atributo | Valor |
|---|---:|
| Vida máxima | 100 |
| Mana máxima | 100 |
| Velocidade normal | 5 m/s |
| Velocidade correndo | 7 m/s |
| Velocidade agachado | 2,5 m/s |
| Altura do pulo | 1 m |
| Campo de visão padrão | 90° |
| Campo de visão configurável | 70° a 110° |

Implementar:

- Corrida ilimitada.
- Agachamento.
- Pulo.
- Movimento suave da câmera.
- Head bob discreto.
- Weapon sway.
- Inércia visual das armas.
- Animações de respiração.
- Recuo da câmera.
- Sensibilidade configurável.
- Opção para desativar tremores e head bob.

Priorize a responsividade dos comandos.

## 5. Sistema de combate simultâneo

Esta é uma das mecânicas mais importantes do projeto.

O jogador deve permanecer com as duas mãos visíveis simultaneamente.

- Mão direita equipada com uma arma de fogo.
- Mão esquerda equipada com um poder sobrenatural.

O jogador deve conseguir disparar armas e utilizar poderes simultaneamente, sem precisar alternar entre modo de magia e modo de arma.

As mãos devem possuir modelos 3D próprios, animações independentes e efeitos visuais que indiquem qual poder está equipado.

A mão esquerda deve apresentar alterações físicas provocadas pelos experimentos genéticos.

## 6. Armas de fogo

O jogo terá exatamente duas armas utilizáveis.

### 6.1. Revólver

Um revólver industrial de seis tiros, pesado, desgastado e com acabamento metálico.

Deve apresentar excelente precisão e recompensar headshots.

| Atributo | Valor inicial |
|---|---:|
| Dano corporal | 35 |
| Multiplicador de headshot | 3x |
| Dano de headshot | 105 |
| Capacidade | 6 |
| Reserva máxima | 72 |
| Cadência | 180 RPM |
| Recarga | 2 segundos |
| Alcance efetivo | 40 metros |

Implementar:

- Animação do cão do revólver.
- Rotação do tambor.
- Abertura do tambor durante a recarga.
- Ejeção dos cartuchos usados.
- Inserção de munição.
- Clarão do disparo.
- Fumaça saindo do cano.
- Recuo vertical satisfatório.
- Pequena variação horizontal.
- Retorno suave da mira.

O revólver deve ser especialmente eficiente em média e longa distância.

### 6.2. Escopeta Lever Action

Uma escopeta de ação por alavanca com aparência industrial, madeira desgastada e metal enferrujado.

Deve transmitir uma sensação extremamente poderosa em curta distância.

| Atributo | Valor inicial |
|---|---:|
| Projéteis por disparo | 10 |
| Dano por projétil | 14 |
| Dano corporal máximo | 140 |
| Multiplicador de headshot | 2x |
| Capacidade | 6 |
| Reserva máxima | 36 |
| Intervalo entre disparos | 0,9 segundo |
| Recarga por cartucho | 0,55 segundo |
| Alcance ideal | Até 8 metros |

Implementar:

- Dispersão individual dos projéteis.
- Redução de dano conforme a distância.
- Acionamento visível da alavanca.
- Ejeção de cartucho após o disparo.
- Recarga individual de cartuchos.
- Possibilidade de interromper a recarga.
- Recuo forte.
- Clarão intenso.
- Fumaça.
- Impacto físico nos inimigos.
- Possibilidade de atingir múltiplos inimigos.

A animação da alavanca deve ser uma das mais satisfatórias do jogo.

## 7. Poderes sobrenaturais

O jogador terá acesso a três poderes, alimentados por uma barra de mana.

Cada poder deve possuir uma identidade visual própria, utilidade tática e animações exclusivas.

### 7.1. Descarga Abissal — Eletricidade

O jogador lança uma descarga elétrica pela mão esquerda.

| Atributo | Valor |
|---|---:|
| Custo de mana | 15 |
| Dano | 25 |
| Atordoamento | 2 segundos |
| Alcance | 18 metros |
| Recarga | 0,8 segundo |

Características:

- Raios saindo dos dedos.
- Eletricidade percorrendo o braço.
- Iluminação dinâmica azulada.
- Interrupção de ataques inimigos.
- Propagação para até três inimigos próximos, contando o alvo inicial.
- Eletrificação de poças de água.
- Inimigos eletrocutados apresentam espasmos.

### 7.2. Maré Gravitacional — Levitação

Uma habilidade que manipula a gravidade e lança inimigos para o alto, inspirada na mecânica de levitação de Bucking Bronco.

| Atributo | Valor |
|---|---:|
| Custo de mana | 30 |
| Raio de ação | 5 metros |
| Duração | 3 segundos |
| Altura de levitação | 1,8 metro |
| Dano de queda | 20 |
| Recarga | 3 segundos |

Características:

- O jogador realiza um movimento ascendente com a mão.
- Uma onda de energia percorre o chão.
- Os inimigos são levantados no ar.
- Os inimigos ficam temporariamente incapazes de atacar.
- Permanecem vulneráveis a disparos e headshots.
- Objetos pequenos também podem levitar.
- O efeito deve respeitar a altura do teto.

Utilizar efeitos visuais em tons de roxo e dourado.

### 7.3. Zero Abissal — Congelamento

Uma habilidade de congelamento inspirada nas mecânicas de Winter Blast.

| Atributo | Valor |
|---|---:|
| Custo de mana | 25 |
| Dano inicial | 10 |
| Duração | 4 segundos |
| Alcance | 12 metros |
| Recarga | 2 segundos |

Características:

- A mão esquerda fica coberta de gelo.
- Vapor gelado sai dos dedos.
- O jogador dispara uma rajada congelante.
- Inimigos atingidos ficam completamente imóveis.
- Inimigos congelados recebem 50% de dano adicional.
- Inimigos mortos durante o congelamento se fragmentam em pedaços de gelo.
- Criar partículas e cristais de gelo sobre os modelos.

### Combinações de poderes

Implementar interações que incentivem a criatividade do jogador.

| Combinação | Resultado |
|---|---|
| Eletricidade + água | Dano elétrico em área |
| Levitação + escopeta | Inimigos arremessados pelo impacto |
| Congelamento + escopeta | Fragmentação do inimigo |
| Eletricidade + revólver | Facilidade para executar headshots |
| Levitação + congelamento | Inimigo congelado em suspensão e dano de queda |

## 8. Inimigos e inteligência artificial

O jogo terá quatro arquétipos de inimigos, cada um com comportamento e silhueta facilmente reconhecíveis.

Todos devem possuir modelos originais com aparência de humanos ou animais afetados por mutações submarinas.

### 8.1. Deformado — Corpo a corpo

Um antigo funcionário da instalação, extremamente agressivo, magro e deformado.

| Atributo | Valor |
|---|---:|
| Vida | 45 |
| Velocidade | 8 m/s |
| Dano | 12 |
| Intervalo entre ataques | 1,2 segundo |
| Alcance | 1,5 metro |

Comportamento:

- Corre mais rápido que o jogador.
- Avança agressivamente.
- Utiliza ferramentas industriais como armas.
- Possui pouca resistência.
- Pode ser eliminado com um headshot.
- Tenta cercar o jogador quando está em grupo.

### 8.2. Atirador — Revólver

Um funcionário mutante utilizando o mesmo modelo de revólver do jogador.

| Atributo | Valor |
|---|---:|
| Vida | 100 |
| Velocidade | 3,5 m/s |
| Dano por tiro | 12 |
| Precisão média | 55% |
| Capacidade | 6 |
| Distância preferencial | 10 a 20 metros |
| Drop | 3 a 5 balas de revólver |

Comportamento:

- Mantém distância do jogador.
- Utiliza coberturas.
- Precisa recarregar após seis disparos.
- Possui tempo de reação.
- Pode errar disparos.
- Tenta reposicionar-se quando ameaçado.
- Sempre deixa munição de revólver ao morrer.

A precisão deve considerar distância, movimentação e visibilidade.

### 8.3. Executor — Escopeta

Um antigo segurança da instalação utilizando colete balístico e escopeta de ação por alavanca.

| Atributo | Valor |
|---|---:|
| Vida | 200 |
| Velocidade | 3,8 m/s |
| Dano máximo por disparo | 30 |
| Intervalo entre disparos | 2 segundos |
| Distância preferencial | 3 a 8 metros |
| Drop | 2 a 3 cartuchos |

Comportamento:

- Possui exatamente o dobro da vida do atirador.
- Utiliza colete balístico claramente visível.
- Tenta reduzir a distância até o jogador.
- É extremamente perigoso em curta distância.
- Possui animação de preparação antes de disparar.
- Utiliza a alavanca após cada disparo.
- Sempre deixa munição de escopeta.

O colete inicialmente terá função visual, pois a resistência adicional já estará representada pelos 200 pontos de vida.

### 8.4. Cão Abissal — Cachorro mutante

Um cachorro infectado por organismos marinhos, com aparência cadavérica, dentes expostos e mutações.

| Atributo | Valor |
|---|---:|
| Vida | 40 |
| Velocidade | 8,5 m/s |
| Dano da mordida | 10 |
| Dano do salto | 15 |
| Distância de salto | Até 6 metros |
| Recarga do salto | 3 segundos |

Comportamento:

- Corre em direção ao jogador.
- Possui movimentação rápida e irregular.
- Salta para atacar a distâncias maiores.
- Apresenta uma breve preparação antes do salto.
- Possui período de recuperação caso erre.
- Tenta atacar pelos lados.
- Pode ser atingido durante o salto.

### Sistema geral de IA

Utilize NavMesh e uma máquina de estados organizada.

Estados necessários:

- Idle.
- Patrol.
- Investigate.
- Alert.
- Chase.
- Attack.
- TakeCover.
- Reload.
- Stunned.
- Frozen.
- Levitating.
- Death.

Os inimigos devem conseguir ouvir tiros, investigar barulhos, detectar o jogador por linha de visão e perder sua localização quando ele se esconder.

Evite inimigos com conhecimento permanente da posição do jogador ou disparos através de paredes.

## 9. Gunplay, gore e feedback

Esta é uma das maiores prioridades do projeto.

Quero que cada disparo seja extremamente satisfatório, com feedback visual, físico e sonoro.

### Sistema de dano localizado

Implementar hitboxes separadas.

| Região | Multiplicador padrão |
|---|---:|
| Cabeça | Conforme a arma |
| Tronco | 1x |
| Braços | 0,75x |
| Pernas | 0,8x |

### Sistema de gore

Desenvolver violência gráfica estilizada e pixelada, com:

- Partículas de sangue direcionais.
- Sangue nas paredes e no chão.
- Poças de sangue.
- Desmembramento em mortes de alto impacto.
- Destruição da cabeça em headshots fatais.
- Fragmentos estilizados.
- Ragdoll.
- Reação física conforme a direção do disparo.
- Animações de dor.
- Corpos sendo arremessados por disparos de escopeta.
- Marcas de tiro em superfícies.

Utilizar modelos modulares e substituição de partes do corpo para implementar o desmembramento de maneira otimizada.

### Hitmarkers

| Evento | Feedback |
|---|---|
| Acerto normal | Hitmarker branco |
| Headshot | Hitmarker amarelo |
| Eliminação | Hitmarker vermelho |
| Headshot fatal | Hitmarker vermelho ampliado com efeito especial |

Implementar também:

- Animação rápida do hitmarker.
- Som de confirmação de acerto.
- Som exclusivo de eliminação.
- Som exclusivo de headshot.
- Pequeno tremor de câmera.
- Recuo visual da arma.
- Hitstop discreto de 30 a 50 milissegundos em eliminações de alto impacto.

Todos esses efeitos devem ser configuráveis para evitar desconforto.

## 10. Sistema de recursos

Os recursos devem ser distribuídos de forma que recompensem a exploração e permitam diferentes estratégias de combate.

Não implementar regeneração automática de vida.

A mana inicialmente também será recuperada apenas por consumíveis, podendo ser ajustada após os testes.

### Consumíveis

| Recurso | Recuperação | Limite carregado |
|---|---:|---:|
| Kit médico | 40 HP | 3 |
| Poção de mana | 50 MP | 3 |
| Caixa de munição de revólver | 12 balas | Reserva de 72 |
| Caixa de munição de escopeta | 6 cartuchos | Reserva de 36 |

### Equipamento inicial

- 100 pontos de vida.
- 100 pontos de mana.
- Revólver carregado.
- 24 balas de reserva.
- 1 kit médico.
- 1 poção de mana.
- Poder elétrico desbloqueado.

Os demais poderes e a escopeta devem ser encontrados durante a primeira fase, permitindo uma progressão gradual.

### Distribuição dos recursos

- 60% em locais relativamente visíveis.
- 30% em locais levemente escondidos.
- 10% em áreas secretas.

Exemplos de esconderijos:

- Atrás de caixas.
- Dentro de armários.
- Embaixo de mesas.
- Banheiros.
- Salas de manutenção.
- Vestiários.
- Dentro de tubulações acessíveis.
- Atrás de objetos destrutíveis.
- Salas opcionais.

Não colocar recursos essenciais em locais excessivamente difíceis de encontrar.

## 11. Level design — Fase 1

### Setor 01 — Complexo de Pesquisa Pelágica

Duração desejada de 5 a 7 minutos.

O jogador acorda em uma enfermaria destruída e precisa restaurar a energia para acessar um elevador industrial.

A fase deve possuir corredores estreitos, áreas abertas para combate, caminhos alternativos e pequenas áreas de exploração.

### Distribuição de inimigos

| Inimigo | Quantidade | Porcentagem |
|---|---:|---:|
| Deformado | 7 | 20% |
| Atirador | 14 | 40% |
| Executor | 7 | 20% |
| Cão Abissal | 7 | 20% |
| Total | 35 | 100% |

### Estrutura da fase

| Área | Corpo a corpo | Revólver | Escopeta | Cães | Total |
|---|---:|---:|---:|---:|---:|
| Enfermaria | 2 | 1 | 0 | 0 | 3 |
| Corredor residencial | 1 | 2 | 0 | 2 | 5 |
| Laboratório | 1 | 3 | 1 | 1 | 6 |
| Refeitório | 1 | 3 | 2 | 1 | 7 |
| Sala de máquinas | 1 | 2 | 2 | 2 | 7 |
| Elevador industrial | 1 | 3 | 2 | 1 | 7 |
| Total | 7 | 14 | 7 | 7 | 35 |

### Progressão

1. Acordar na enfermaria.
2. Encontrar o revólver e aprender a utilizar a eletricidade.
3. Atravessar os corredores residenciais.
4. Encontrar a escopeta antes do primeiro Executor.
5. Desbloquear o poder de congelamento no laboratório.
6. Atravessar o refeitório.
7. Encontrar o poder de levitação.
8. Restaurar a energia na sala de máquinas.
9. Sobreviver ao combate final.
10. Utilizar o elevador.

Considere o revólver como parte do equipamento inicial após a breve introdução.

### Recursos iniciais distribuídos pela fase

| Recurso | Quantidade |
|---|---:|
| Kits médicos | 6 |
| Poções de mana | 7 |
| Caixas de revólver | 4 |
| Caixas de escopeta | 4 |

Esses recursos são adicionais à munição deixada pelos inimigos.

Ajustar as quantidades após testes reais de consumo.

## 12. Level design — Fase 2

### Setor 02 — Estação de Evacuação Hadal

Duração desejada de 5 a 7 minutos.

A segunda fase deve apresentar uma instalação mais deteriorada, com maior presença de água, falhas elétricas, iluminação vermelha e sinais de colapso estrutural.

O jogador precisa desativar duas travas de segurança e alcançar uma cápsula de fuga.

### Distribuição de inimigos

| Inimigo | Quantidade | Porcentagem |
|---|---:|---:|
| Deformado | 8 | 20% |
| Atirador | 16 | 40% |
| Executor | 8 | 20% |
| Cão Abissal | 8 | 20% |
| Total | 40 | 100% |

### Estrutura da fase

| Área | Corpo a corpo | Revólver | Escopeta | Cães | Total |
|---|---:|---:|---:|---:|---:|
| Estação de transferência | 1 | 2 | 1 | 1 | 5 |
| Galeria panorâmica | 1 | 3 | 1 | 2 | 7 |
| Central elétrica | 2 | 3 | 1 | 1 | 7 |
| Ala de manutenção | 1 | 2 | 2 | 2 | 7 |
| Hangar submarino | 1 | 3 | 2 | 1 | 7 |
| Câmara de evacuação | 2 | 3 | 1 | 1 | 7 |
| Total | 8 | 16 | 8 | 8 | 40 |

### Elementos especiais

- Corredores parcialmente inundados.
- Janelas panorâmicas para o oceano.
- Criaturas gigantes passando ao fundo.
- Tubulações explodindo.
- Vazamentos de alta pressão.
- Portas com defeito.
- Alarmes de emergência.
- Iluminação falhando.
- Poças de água que podem ser eletrificadas.
- Áreas com diferentes níveis de altura.
- Combate final durante a preparação da cápsula.

### Recursos distribuídos pela fase

| Recurso | Quantidade |
|---|---:|
| Kits médicos | 7 |
| Poções de mana | 8 |
| Caixas de revólver | 4 |
| Caixas de escopeta | 5 |

O inventário restante da primeira fase deve ser preservado.

Ao concluir a fase, mostrar a cápsula subindo em direção à superfície enquanto a instalação desaparece nas profundezas.

## 13. Filosofia de construção dos mapas

Não quero que os mapas sejam apenas corredores retangulares conectados a salas vazias.

Cada ambiente deve possuir uma função arquitetônica coerente.

Implementar:

- Rotas alternativas.
- Atalhos desbloqueáveis.
- Áreas opcionais.
- Salas secretas.
- Coberturas.
- Passarelas.
- Escadas.
- Diferenças de altura.
- Portas automáticas.
- Objetos destrutíveis.
- Pontos de referência visuais.
- Sinalização ambiental.
- Pequenas histórias contadas pelo cenário.

Alternar entre momentos de tensão, combate intenso e exploração.

Evitar colocar todos os inimigos de uma área atacando simultaneamente sem considerar o equilíbrio.

## 14. Interface e HUD

Criar uma interface original com identidade retroindustrial e elementos metálicos.

### Canto superior esquerdo

- Barra de vida vermelha.
- Barra de mana azul.
- Ícone do poder equipado.
- Quantidade de kits médicos.
- Quantidade de poções de mana.

### Canto inferior direito

- Ícone da arma.
- Munição carregada.
- Munição de reserva.
- Indicador de recarga.

### Centro da tela

- Mira pequena e dinâmica.
- Hitmarkers.
- Indicador de interação.
- Notificações discretas de coleta.

### Efeitos adicionais

- Vinheta vermelha quando estiver com pouca vida.
- Indicação da direção do dano.
- Animação das barras ao receber dano.
- Efeito visual ao recuperar vida e mana.
- Aviso de munição baixa.

Não utilizar barras de vida flutuantes sobre os inimigos.

## 15. Controles

| Tecla | Ação |
|---|---|
| W A S D | Movimentação |
| Mouse | Câmera |
| Botão esquerdo | Disparar arma |
| Botão direito | Utilizar poder |
| R | Recarregar |
| 1 | Revólver |
| 2 | Escopeta |
| 3 | Eletricidade |
| 4 | Levitação |
| 5 | Congelamento |
| Scroll | Alternar poderes |
| Q | Alternar arma |
| E | Interagir |
| F | Utilizar kit médico |
| G | Utilizar poção de mana |
| Shift | Correr |
| Ctrl | Agachar |
| Espaço | Pular |
| Esc | Pausar |

Permitir remapeamento dos controles se possível.

## 16. Design sonoro

O áudio é fundamental para a atmosfera e para a satisfação dos disparos.

Implementar:

- Disparos com impacto e graves.
- Sons mecânicos das armas.
- Cartuchos caindo no chão.
- Sons de impacto em carne, metal, vidro e concreto.
- Sons específicos de headshots.
- Sons de eletricidade, congelamento e levitação.
- Passos diferentes conforme a superfície.
- Água pingando.
- Estruturas metálicas rangendo.
- Alarmes distantes.
- Ruídos oceânicos.
- Vocalizações dos inimigos.
- Respiração do jogador.
- Reverberação em ambientes fechados.
- Áudio espacial 3D.

Utilize recursos sonoros originais ou com licenças compatíveis com o projeto.

## 17. Menus e sistemas adicionais

Implementar um menu principal contendo:

- Novo jogo.
- Continuar.
- Seleção de fase.
- Configurações.
- Créditos.
- Sair.

Implementar também:

- Menu de pausa.
- Tela de morte.
- Sistema de checkpoints.
- Salvamento local.
- Reinício de fase.
- Tela de conclusão.
- Estatísticas finais.

Estatísticas desejadas:

- Tempo de conclusão.
- Inimigos eliminados.
- Quantidade de headshots.
- Precisão.
- Dano recebido.
- Poderes utilizados.
- Segredos encontrados.

## 18. Otimização

Antes de definir as configurações gráficas finais, identifique as especificações do meu computador, incluindo processador, placa de vídeo e memória RAM.

O objetivo é atingir pelo menos 60 FPS estáveis no meu hardware, se tecnicamente possível.

Utilizar:

- Object Pooling.
- Occlusion Culling.
- Frustum Culling.
- Iluminação pré-calculada quando apropriado.
- Limitação de luzes dinâmicas.
- GPU Instancing.
- Texture Atlas.
- LOD quando necessário.
- Limitação de partículas.
- Limitação de ragdolls ativos.
- Limitação de manchas de sangue.
- Desativação de IA em áreas distantes.
- Controle de resolução interna.

Adicionar opções gráficas para computadores menos potentes.

Não utilizar ray tracing ou tecnologias que exijam placas modernas.

## 19. Organização técnica

Utilize uma arquitetura modular, organizada e de fácil manutenção.

Estruture o projeto aproximadamente desta forma:

Assets/
├── Art/
│   ├── Characters/
│   ├── Weapons/
│   ├── Environment/
│   ├── Materials/
│   └── Textures/
├── Animations/
├── Audio/
├── Prefabs/
│   ├── Enemies/
│   ├── Weapons/
│   ├── Pickups/
│   └── Environment/
├── Scenes/
│   ├── MainMenu.unity
│   ├── TestArena.unity
│   ├── Level01.unity
│   ├── Level02.unity
│   └── Ending.unity
├── Scripts/
│   ├── Player/
│   ├── Weapons/
│   ├── Abilities/
│   ├── Enemies/
│   ├── AI/
│   ├── Combat/
│   ├── Inventory/
│   ├── UI/
│   ├── Audio/
│   └── Managers/
├── ScriptableObjects/
├── Shaders/
├── VFX/
└── Editor/

Utilize ScriptableObjects para armazenar configurações de armas, poderes, inimigos e itens, permitindo ajustes de balanceamento pelo Inspector.

Evite scripts gigantes que concentrem toda a lógica do jogo.

Crie ferramentas de editor para automatizar a montagem de cenas, configuração de prefabs e distribuição de objetos quando isso facilitar o desenvolvimento.

## 20. Recursos artísticos e ferramentas externas

Você pode utilizar ferramentas gratuitas como Blender para criar e editar modelos 3D, animações e texturas.

Pode pesquisar recursos com licenças adequadas em plataformas como:

- Kenney.
- OpenGameArt.
- Poly Haven.
- AmbientCG.
- Freesound.
- Unity Asset Store.
- itch.io.

Verifique a licença individual de cada recurso antes de utilizá-lo.

Mantenha um documento contendo as respectivas fontes e licenças.

Caso não encontre um recurso adequado, desenvolva uma versão original utilizando modelagem procedural, Blender ou ferramentas da própria Unity.

Protótipos podem utilizar formas geométricas temporárias, mas a versão final precisa apresentar armas, mãos, inimigos e ambientes visualmente trabalhados.

## 21. Etapas obrigatórias de desenvolvimento

Desenvolva o projeto em etapas para evitar erros e retrabalho.

### Etapa 1 — Preparação

- Verificar meu hardware.
- Verificar programas instalados.
- Instalar dependências necessárias.
- Criar projeto Unity.
- Configurar URP.
- Configurar resolução pixelada.
- Criar estrutura de diretórios.

### Etapa 2 — Protótipo jogável

- Criar uma arena de testes.
- Implementar movimentação.
- Implementar câmera FPS.
- Implementar vida e mana.
- Implementar as duas armas.
- Implementar os três poderes.
- Implementar um inimigo funcional.

### Etapa 3 — Combate completo

- Implementar os quatro inimigos.
- Implementar IA.
- Implementar dano localizado.
- Implementar headshots.
- Implementar gore.
- Implementar hitmarkers.
- Implementar drops.
- Refinar o gunplay.

### Etapa 4 — Apresentação visual

- Criar modelos das mãos.
- Criar modelos das armas.
- Criar modelos dos inimigos.
- Criar animações.
- Criar efeitos visuais.
- Criar shaders pixelados.
- Implementar HUD definitivo.

### Etapa 5 — Primeira fase

- Construir o mapa.
- Implementar objetivos.
- Posicionar os 35 inimigos.
- Distribuir recursos.
- Configurar iluminação.
- Implementar checkpoints.
- Testar duração e dificuldade.

### Etapa 6 — Segunda fase

- Construir o segundo mapa.
- Posicionar os 40 inimigos.
- Implementar eventos ambientais.
- Implementar os objetivos.
- Implementar a cápsula de fuga.
- Criar o encerramento.

### Etapa 7 — Polimento

- Finalizar menus.
- Finalizar áudio.
- Melhorar animações.
- Ajustar balanceamento.
- Otimizar desempenho.
- Corrigir bugs.
- Testar o jogo completo.

### Etapa 8 — Entrega

- Gerar uma build executável para Windows x64.
- Entregar o projeto Unity completo e editável.
- Criar um README.
- Documentar controles.
- Documentar como alterar atributos.
- Documentar dependências e licenças.
- Informar problemas conhecidos.

## 22. Regras de execução para você, Claude

Durante todo o desenvolvimento:

1. Trabalhe diretamente nos arquivos do projeto.
2. Não entregue somente trechos de código.
3. Não considere uma funcionalidade concluída sem verificar sua implementação.
4. Corrija erros de compilação antes de avançar.
5. Utilize o console e os logs da Unity para identificar problemas.
6. Não apague arquivos pessoais ou projetos existentes.
7. Não faça compras ou assine serviços.
8. Não utilize recursos pirateados.
9. Não simplifique funcionalidades importantes sem me consultar.
10. Não substitua o projeto por um jogo de navegador.
11. Não declare que o jogo foi testado se os testes não foram executados.
12. Faça backups ou commits locais antes de alterações estruturais importantes.
13. Mantenha um arquivo PROGRESS.md atualizado.
14. Mantenha um arquivo GAME_DESIGN.md contendo as especificações.
15. Mantenha um arquivo TODO.md contendo as tarefas pendentes.
16. Registre as decisões importantes para permitir a continuidade em outras sessões.
17. Continue trabalhando autonomamente sempre que houver uma próxima etapa possível.

Se houver limitações de contexto, registre exatamente onde parou e quais arquivos precisam ser modificados na próxima sessão.

## 23. Prioridades de qualidade

Caso seja necessário priorizar partes do desenvolvimento, siga esta ordem:

1. Gunplay satisfatório.
2. Funcionamento simultâneo das armas e poderes.
3. Movimentação responsiva.
4. Inteligência artificial.
5. Headshots, gore e feedback de impacto.
6. Estética pixelada.
7. Atmosfera submarina.
8. Qualidade dos mapas.
9. Otimização.
10. História e elementos secundários.

## 24. Critérios de conclusão

O projeto somente poderá ser considerado concluído quando possuir:

- [ ] Duas fases completas e jogáveis.
- [ ] Aproximadamente cinco minutos de duração por fase, verificados em testes.
- [ ] 75 inimigos distribuídos pelas duas fases.
- [ ] Quatro tipos de inimigos funcionais.
- [ ] Duas armas com animações completas.
- [ ] Três poderes sobrenaturais funcionais.
- [ ] Arma direita e poder esquerdo simultâneos.
- [ ] Sistema de vida e mana.
- [ ] Sistema de munição.
- [ ] Kits médicos e poções.
- [ ] Recursos escondidos.
- [ ] Headshots funcionais.
- [ ] Gore e desmembramento.
- [ ] Hitmarkers.
- [ ] Ragdoll.
- [ ] Estética pixelada consistente.
- [ ] Iluminação e ambientação submarina.
- [ ] Menu principal.
- [ ] Sistema de pausa.
- [ ] Checkpoints.
- [ ] Final jogável.
- [ ] Build executável para Windows.
- [ ] Ausência de erros críticos de compilação e execução.

## 25. Início do desenvolvimento

Comece agora verificando meu computador, as ferramentas disponíveis e os requisitos necessários para criar o projeto.

Apresente um breve diagnóstico inicial e, em seguida, inicie o desenvolvimento.

Antes de construir os dois mapas completos, desenvolva uma Vertical Slice, uma pequena demonstração jogável contendo todos os principais sistemas de combate, uma sala submarina visualmente trabalhada, as duas armas, os três poderes e os quatro inimigos.

Utilize essa demonstração para validar a qualidade do combate, a estética e o desempenho antes de expandir o jogo.

Quero que o resultado final tenha personalidade própria e pareça um jogo indie comercial de terror e ação retrô.

Comece o desenvolvimento efetivo agora.
