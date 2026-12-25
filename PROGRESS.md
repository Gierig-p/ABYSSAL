# Progresso

Atualizado em 25/12/2026. Branch de trabalho: `feat/abyssal-fases`.

| Etapa | Situação |
|---|---|
| 1 Preparação | Concluída |
| 2 Protótipo | Concluída |
| 3 Combate | Concluída |
| 4 Visual | Concluída |
| 5 Fase 1 | Concluída |
| 6 Fase 2 e final | Concluída |
| 7 Polimento | Concluída, exceto a avaliação humana (ver TODO) |
| 8 Entrega | Executável, documentação e projeto prontos |

## Segunda rodada: mudanças pedidas depois da primeira partida
| Mudança | Situação |
|---|---|
| Recarga com a mão esquerda, sem barra de tempo, livre para poderes | Pronta |
| Explosões em área, barris explosivos e o Inchado | Prontos |
| Fuzil Baleeiro (ferrolho, tecla X) | Pronto |
| Inimigos em postos desde o carregamento; visão, audição e grito local | Prontos |
| Equilíbrio, versão final e documentos | Prontos, falta a avaliação humana |

## Resultados medidos
Medidos em 25/12/2026, i5-14600KF, RX 6600, Windows 11. As partidas são de um **jogador automático** que caça todos os inimigos; nenhuma pessoa jogou esta versão ainda.

| Teste | Resultado |
|---|---|
| Arena | 29 de 29 |
| Recarga das três armas, com e sem poder | 10 de 10 |
| Explosões, barris e Inchado | 16 de 16 |
| Fuzil | 16 de 16 |
| Percepção (visão, audição, grito, cão, defesa) | 14 de 14 |
| Menus, salvamento, morte e volta | 16 de 16 |
| Itens e segredos | 5 de 5 |
| Encerramento | 2 de 2 |
| Conversão de uma cópia do salvamento real do autor | 5 de 5 |
| Fase 1, acelerada 5x, 2 partidas na versão final | 2 concluídas, 39/39, 275 e 329 s, 2 e 4 mortes |
| Fase 2, acelerada 5x, 2 partidas na versão final | 2 concluídas, 45/45, 289 e 310 s, 0 e 1 morte |
| Fase 1, velocidade normal, 1 partida | concluída, 39/39, 255 s, 1 morte, média de 509 FPS |
| Fase 2, velocidade normal, 1 partida | concluída, 45/45, 419 s, 2 mortes, média de 535 FPS |
| Desempenho em 2560x1440, 10 inimigos em combate | média de 780 FPS ou mais, 1% pior perto de 500 FPS |
| Desempenho na Fase 2, 45 s com os 45 inimigos | média de 593 FPS, 1% pior 398 FPS |

**Travessia agachado pela rota mais curta, sem ser notado (4 tentativas por área):** enfermaria 4, refeitório 4, máquinas 4, transferência 1, galeria 1. O jogador automático não espera a patrulha virar nem usa cobertura, então as duas últimas dependem do momento em que ele entra.

**Durante o ajuste** outras partidas aceleradas tiveram de 1 a 5 mortes. As que falharam foram interrompidas por um limite de tempo do próprio teste, já corrigido.

## Como continuar
- O projeto está em https://github.com/Gierig-p/ABYSSAL. A pasta `Jogo/` guarda o executável publicado; `ArtSource/unity.sh Publish` a refaz. `Builds/` é local e fica fora do git.
- `ArtSource/unity.sh Everything` refaz prefabs, cenas e executável (cerca de 20 s com cache).
- `ArtSource/play.sh <modo> <pasta> [opções]` roda um teste. Capturas em `TestOutput/` (fora do git).
- Leia `GAME_DESIGN.md` para as decisões e `TODO.md` para o que falta.
