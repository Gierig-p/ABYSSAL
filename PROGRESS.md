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

## Resultados medidos
Medidos em 25/12/2026, i5-14600KF, RX 6600, Windows 11. As partidas são de um **jogador automático**, não de uma pessoa. Nas partidas aceleradas (5x) o tempo indicado é o do jogo.

| Teste | Resultado |
|---|---|
| Arena (armas, poderes, combinações, IA, gore) | 28 de 28 |
| Menus, salvamento, morte e volta | 16 de 16 |
| Encerramento | 2 de 2 |
| Segredos e coleta de todos os itens | 5 de 5; 3 segredos por fase |
| Fase 1, velocidade normal | concluída, 35/35, 216 s, 1 morte |
| Fase 1, acelerada, 4 partidas | 4 concluídas, 35/35, 203 a 228 s, 1 a 2 mortes |
| Fase 2, velocidade normal | concluída, 40/40, 236 s, 1 morte |
| Fase 2, acelerada, 2 partidas | 2 concluídas, 40/40, 267 e 269 s, 2 mortes cada |
| Desempenho em 2560x1440, qualidade alta, 10 inimigos | média de 770 FPS ou mais, 1% pior de 460 FPS ou mais |

**Duração:** o jogador automático vai direto ao objetivo e leva de 3,5 a 4,5 minutos por fase. A meta de 5 a 7 minutos para uma pessoa ainda não foi medida.

As partidas aceleradas da Fase 2 são da versão imediatamente anterior ao ajuste de volta do checkpoint. A de velocidade normal já inclui o ajuste. Os segredos foram testados colocando o jogador dentro da área; o acesso a pé foi validado pela malha de navegação na montagem da fase.

## Como continuar
- `ArtSource/unity.sh Everything` refaz prefabs, cenas e executável (cerca de 20 s com cache).
- `ArtSource/play.sh <modo> <pasta> [opções]` roda um teste. Capturas em `TestOutput/` (fora do git).
- Leia `GAME_DESIGN.md` para as decisões e `TODO.md` para o que falta.
