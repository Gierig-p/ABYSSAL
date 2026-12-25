# Pendências e problemas conhecidos

## Corrigido após a primeira partida do autor
- [x] Setor 2, Galeria panorâmica: a escada lateral do mezanino ficava na frente da porta da Eclusa central. Foi para o meio da lateral. A montagem das fases agora acusa qualquer porta obstruída (`LevelKit.Clearance`).

## Precisa de uma pessoa
- [ ] Jogar as duas fases do começo ao fim. Todos os testes foram feitos por um jogador automático, que não explora e não julga sensação de tiro, medo nem clareza.
- [ ] Ouvir o áudio. Os arquivos foram verificados (nenhum mudo ou saturado), mas ninguém ouviu a mixagem.
- [ ] Confirmar duração e dificuldade. A meta é de 5 a 7 minutos por fase.

## Problemas conhecidos
- **O jogo caiu uma vez ao fechar**, dentro do driver de vídeo da AMD (`amdxx64.dll`), depois de já ter encerrado a partida. Não se repetiu em mais de 25 fechamentos seguintes. O progresso é gravado nos checkpoints, não ao sair. A causa não foi encontrada. `ArtSource/dump.py` lê o registro da falha.
- **A sala de máquinas da Fase 1 é o ponto mais difícil.** O jogador automático quase sempre morre lá ao menos uma vez.
- As fases são escuras de propósito. Há controle de brilho nas configurações.
- O jogador automático às vezes trava alguns segundos em móveis e se solta sozinho. Isso não impediu a conclusão das fases.
- Não testado em outra placa de vídeo, em notebook nem com outra versão do Windows.
- Controle (gamepad) não é suportado.

## Ideias
- [ ] Mais variações de vozes dos inimigos.
- [ ] Níveis de dificuldade.
