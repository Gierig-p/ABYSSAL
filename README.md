# ABYSSAL

FPS de ação, terror e sobrevivência para Windows, com visual retrô pixelado. Uma arma na mão direita, um poder na esquerda, os dois ao mesmo tempo, quatro quilômetros abaixo da superfície.

**Para jogar:** abra `Builds/Windows/ABYSSAL.exe`. Não precisa instalar nada.

## Controles

| Tecla | Ação | Tecla | Ação |
|---|---|---|---|
| W A S D | Mover | Botão esquerdo | Disparar |
| Mouse | Câmera | Botão direito | Usar poder |
| Shift | Correr | R | Recarregar |
| Ctrl | Agachar | 1 / 2 | Revólver / escopeta |
| Espaço | Pular | Q | Alternar arma |
| E | Interagir | 3 / 4 / 5 | Eletricidade / levitação / congelamento |
| F | Kit médico | Scroll | Alternar poder |
| G | Poção de mana | Esc | Pausar |

Todas as teclas podem ser trocadas em **Configurações > Controles**. A recarga da escopeta pode ser interrompida com um disparo.

### Combinações
- Eletricidade em água: a poça inteira conduz. Vale para inimigos e para você.
- Congelamento + escopeta: o inimigo se estilhaça. Alvos congelados recebem 50% a mais de dano.
- Levitação + tiros: alvos no ar ficam expostos e ainda sofrem dano de queda.

## Computadores mais fracos
Em **Configurações > Vídeo**, reduza *Qualidade* e *Resolução interna*, e use *Limite de FPS*. Se a imagem estiver escura, aumente o *Brilho*.

## Abrir e editar o projeto
1. Instale a Unity **6000.3.31f1** com o módulo *Windows Build Support* (Mono).
2. No Unity Hub, *Add project from disk* e escolha esta pasta.
3. Abra `Assets/Scenes/MainMenu.unity` e aperte Play.

### Alterar atributos
Tudo fica em `Assets/ScriptableObjects` e pode ser editado no Inspector, sem programar:

| Arquivo | O que controla |
|---|---|
| `Jogador` | vida, mana, velocidades, salto, agachamento |
| `Revolver`, `Escopeta` | dano, headshot, cadência, recarga, dispersão, recuo |
| `Descarga Abissal`, `Mare Gravitacional`, `Zero Abissal` | custo de mana, dano, alcance, duração, recarga |
| `Deformado`, `Atirador`, `Executor`, `Cao Abissal` | vida, velocidade, dano, percepção, itens deixados |
| `Kit Medico`, `Pocao de Mana`, `Balas de Revolver`, `Cartuchos` | quantidade recebida e limite carregado |

Depois gere o jogo pelo menu **Abyssal > 9. Gerar executável Windows x64**.

### Alterar os mapas
As fases são montadas por código em `Assets/Editor/SceneLevel01.cs` e `SceneLevel02.cs`, com o kit `LevelKit.cs`. O menu **Abyssal > 5** ou **6** refaz a cena. Você também pode editar a cena à mão, mas **refazer pelo menu apaga as edições manuais dela**.

### Refazer os recursos (opcional)
Com o Blender 5.x: `blender -b --factory-startup --python ArtSource/build_models.py` (e `build_textures.py`, `build_audio.py`). Depois, menus **Abyssal > 2** e **3**.

## Testes automáticos
```
Builds\Windows\ABYSSAL.exe -screen-fullscreen 0 -autotest arena -testout C:\pasta
```
Modos: `items`, `arena`, `level1`, `level2`, `menu`, `ending`, `perf`, `tour0`, `tour1`, `tour2`. O resultado sai em `<modo>_relatorio.txt`, com capturas de tela. Testes não alteram seu salvamento nem suas configurações.

## Dependências e licenças
Veja [Docs/LICENCAS_E_FONTES.md](Docs/LICENCAS_E_FONTES.md).

## Problemas conhecidos
Veja [TODO.md](TODO.md).
