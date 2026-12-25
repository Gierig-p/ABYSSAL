# ABYSSAL — documento de design

Especificação integral do autor: [Docs/ESPECIFICACAO_ORIGINAL.md](Docs/ESPECIFICACAO_ORIGINAL.md). Aqui ficam o que foi construído e as decisões tomadas.

## Pilares (em ordem de prioridade)
Gunplay; arma e poder simultâneos; movimento; IA; headshots e gore; visual pixelado; atmosfera; mapas; desempenho; história.

## Estrutura
| Cena | Conteúdo |
|---|---|
| MainMenu | Mirante com vista para a estação |
| TestArena | Arena livre com arsenal completo |
| Level01 | Setor 01, Complexo de Pesquisa Pelágica: 27 salas, 35 inimigos, 3 segredos |
| Level02 | Setor 02, Estação de Evacuação Hadal: 20 salas, 40 inimigos, 3 segredos |
| Ending | A cápsula sobe enquanto a estação se apaga |

### Fase 1
Enfermaria (2/1/0/0), Residencial (1/2/0/2), Laboratório (1/3/1/1), Refeitório (1/3/2/1), Máquinas (1/2/2/2), Elevador (1/3/2/1), na ordem Deformado/Atirador/Executor/Cão. Total 7/14/7/7.
Recursos: 6 kits, 7 poções, 4 caixas de balas, 4 de cartuchos.
Segredos: almoxarifado atrás da grade na cirurgia; esconderijo atrás das tábuas no corredor B; vão sob o painel do gerador. Atalho: escada de serviço entre o elevador e a sala comum.

### Fase 2
Transferência (1/2/1/1), Galeria (1/3/1/2), Central elétrica (2/3/1/1), Manutenção (1/2/2/2), Hangar (1/3/2/1), Evacuação (2/3/1/1). Total 8/16/8/8.
Recursos: 7 kits, 8 poções, 4 caixas de balas, 5 de cartuchos.
As duas travas podem ser desativadas em qualquer ordem. Segredos: cofre atrás da bilheteria; sala de cabos; vestiário do corredor alagado.

## Decisões
- **Alavanca com uma mão.** A mão esquerda está sempre com um poder, então a escopeta é engatilhada girando a arma na direita.
- **Munição flutua** da mão mutante até a arma na recarga, pelo mesmo motivo.
- **Sem regeneração de vida.** Só kits curam.
- **Água eletrificada fere o jogador** (3 por pulso).
- **No máximo 2 inimigos corpo a corpo e 2 atiradores atacam ao mesmo tempo.** Os outros se reposicionam.
- **Voltar de um checkpoint garante** ao menos 75 de vida, 60 de mana, 1 kit, 1 poção e 12 balas. Sem isso, um checkpoint salvo com pouca vida virava um ciclo sem saída.
- **Mortes seguidas no mesmo checkpoint** aumentam esse mínimo, até 3 kits, 3 poções, 24 balas e 12 cartuchos, com vida e mana cheias. Zera no checkpoint seguinte. Num teste, a sala de máquinas matou o jogador automático 7 vezes seguidas.
- **Sala de máquinas:** as ondas seguintes entram em até 40 s (antes, 24 s).
- **Revólver já na mão no início**, como a especificação permite ("parte do equipamento inicial").
- **Tudo é gerado por código**, exceto duas fontes livres. Evita dúvida de licença e permite refazer qualquer recurso.
- **Iluminação em tempo real** com poucas sombras, em vez de pré-calculada. As luzes piscam e apagam, e o desempenho sobra.
- **Sem LOD.** Os modelos já têm poucos polígonos.
