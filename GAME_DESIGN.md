# ABYSSAL — documento de design

Especificação integral do autor: [Docs/ESPECIFICACAO_ORIGINAL.md](Docs/ESPECIFICACAO_ORIGINAL.md). Aqui ficam o que foi construído e as decisões tomadas.

## Pilares (em ordem de prioridade)
Gunplay; arma e poder simultâneos; movimento; IA; headshots e gore; visual pixelado; atmosfera; mapas; desempenho; história.

## Estrutura
| Cena | Conteúdo |
|---|---|
| MainMenu | Mirante com vista para a estação |
| TestArena | Arena livre com arsenal completo |
| Level01 | Setor 01, Complexo de Pesquisa Pelágica: 27 salas, 39 inimigos, 3 segredos |
| Level02 | Setor 02, Estação de Evacuação Hadal: 20 salas, 45 inimigos, 3 segredos |
| Ending | A cápsula sobe enquanto a estação se apaga |

### Fase 1
Na ordem Deformado/Atirador/Executor/Cão/Inchado: Enfermaria 2/1/0/0/0, Residencial 1/2/0/2/0, Laboratório 1/3/1/1/1, Refeitório 1/3/2/1/1, Máquinas 1/2/2/2/1, Elevador 1/3/2/1/1. Total 7/14/7/7/4 = 39.
Recursos: 8 kits, 8 poções, 4 caixas de balas, 4 de cartuchos, 3 de balas de fuzil. 12 barris explosivos. O fuzil está na escadaria antes da sala de máquinas.
Segredos: almoxarifado atrás da grade na cirurgia; esconderijo atrás das tábuas no corredor B; vão sob o painel do gerador. Atalho: escada de serviço entre o elevador e a sala comum.

### Fase 2
Transferência 1/2/1/1/0, Galeria 1/3/1/2/1, Central elétrica 2/3/1/1/1, Manutenção 1/2/2/2/1, Hangar 1/3/2/1/1, Evacuação 2/3/1/1/1. Total 8/16/8/8/5 = 45.
Recursos: 10 kits, 9 poções, 4 caixas de balas, 6 de cartuchos, 4 de balas de fuzil. 14 barris explosivos. Há outro fuzil na sala de chegada.
As duas travas podem ser desativadas em qualquer ordem. Segredos: cofre atrás da bilheteria; sala de cabos; vestiário do corredor alagado.

## Mudanças pedidas pelo autor depois da primeira partida (25/12/2026)
Valem sobre a especificação original, inclusive onde ela fala em "duas armas" e quatro tipos de inimigo.
- **Recarga sem barra de tempo.** A mão esquerda carrega a arma de verdade. Se o jogador usa um poder, ela larga a arma, lança e volta; a recarga continua.
- **Inchado:** 1 de vida, corre até o jogador, incha e explode depois de um aviso. A explosão também fere os outros inimigos.
- **Fuzil Baleeiro** (inspirado na Kar98): ferrolho a cada tiro, pente de 5, reserva máxima de 10. Um tiro no tronco ou na cabeça mata qualquer inimigo. Cada caixa traz 3 balas.
- **Barris explosivos** perto dos postos inimigos: raio de 5 m, 170 de dano nos inimigos e 55 no jogador no centro.
- **Nenhum inimigo surge do nada.** Todos existem desde o carregamento, em postos: de costas, em patrulha, em passarelas, dormindo ou em gargalos.
- **Defesas do elevador e da cápsula:** os inimigos já esperam em salas vizinhas trancadas e entram quando o alarme toca.

## Percepção dos inimigos
- **Visão:** cone de 110°, bloqueado por paredes. Notar leva cerca de 0,5 s de perto e até 2 s de longe; agachado, na borda do cone ou meio coberto demora mais.
- **Audição:** passos, corrida, tiros e explosões. Paredes abafam. O inimigo vai até a origem aproximada do som, não até o jogador.
- **Alerta:** o grito só chega a quem está perto (11 m no mesmo grupo, 7 m nos outros; metade através de paredes).
- **Sem achar ninguém,** o inimigo volta ao posto. Quem acaba de ser alertado não atira na hora.
- **Checkpoint** não grava durante um combate nem com um inimigo vivo ao lado do ponto de volta.
- `LevelKit.Posts` acusa, ao montar a fase, posto virado para a entrada, inalcançável ou colado em outro.

## Decisões
- **Alavanca com uma mão.** A mão esquerda está sempre com um poder, então a escopeta é engatilhada girando a arma na direita.
- **Sem regeneração de vida.** Só kits curam.
- **Água eletrificada fere o jogador** (3 por pulso).
- **No máximo 2 inimigos corpo a corpo e 2 atiradores atacam ao mesmo tempo.** Os outros se reposicionam.
- **Voltar de um checkpoint garante** ao menos 75 de vida, 60 de mana, 1 kit, 1 poção e 12 balas. Sem isso, um checkpoint salvo com pouca vida virava um ciclo sem saída.
- **Mortes seguidas no mesmo checkpoint** aumentam esse mínimo, até 3 kits, 3 poções, 24 balas e 12 cartuchos, com vida e mana cheias. Zera no checkpoint seguinte. Num teste, a sala de máquinas matou o jogador automático 7 vezes seguidas.
- **Salvamentos antigos** (versão 1) voltam ao início do setor em que estavam, com armas, poderes e itens, vida e mana cheias e um mínimo de 2 kits, 2 poções e 24 balas.
- **Revólver já na mão no início**, como a especificação permite ("parte do equipamento inicial").
- **Tudo é gerado por código**, exceto duas fontes livres. Evita dúvida de licença e permite refazer qualquer recurso.
- **Iluminação em tempo real** com poucas sombras, em vez de pré-calculada. As luzes piscam e apagam, e o desempenho sobra.
- **Sem LOD.** Os modelos já têm poucos polígonos.
