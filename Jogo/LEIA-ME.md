# ABYSSAL

FPS de ação, terror e sobrevivência para Windows, com visual retrô pixelado. Uma arma na mão direita, um poder na esquerda, os dois ao mesmo tempo, quatro quilômetros abaixo da superfície.

## Jogar
O jogo pronto já vem junto do projeto. Não precisa instalar a Unity nem mais nada. É só para Windows de 64 bits.

1. Clone o repositório, ou use **Code > Download ZIP** e extraia o ZIP inteiro.
2. Abra `JOGAR.bat` (ou `Jogo/ABYSSAL.exe`).

Quer só o jogo, sem o projeto? Baixe o ZIP menor em [Releases](https://github.com/Gierig-p/ABYSSAL/releases/latest), extraia e abra `ABYSSAL.exe`.

O executável não tem assinatura digital, então o Windows pode mostrar um aviso do SmartScreen na primeira vez.

## Controles

| Tecla | Ação | Tecla | Ação |
|---|---|---|---|
| W A S D | Mover | Botão esquerdo | Disparar |
| Mouse | Câmera | Botão direito | Usar poder |
| Shift | Correr | R | Recarregar |
| Ctrl | Agachar | 1 / 2 / X | Revólver / escopeta / fuzil |
| Espaço | Pular | Q | Alternar arma |
| E | Interagir | 3 / 4 / 5 | Eletricidade / levitação / congelamento |
| F | Kit médico | Scroll | Alternar poder |
| G | Poção de mana | Esc | Pausar |

Todas as teclas podem ser trocadas em **Configurações > Controles**. A recarga da escopeta pode ser interrompida com um disparo. Usar um poder durante a recarga não a cancela: a mão esquerda larga a arma, lança o poder e volta.

### Combinações
- Eletricidade em água: a poça inteira conduz. Vale para inimigos e para você.
- Congelamento + escopeta: o inimigo se estilhaça. Alvos congelados recebem 50% a mais de dano.
- Barril vermelho + tiro: explode em área e fere todos por perto, inclusive você.
- Inchado: morre com qualquer tiro e explode. Acerte-o perto dos outros inimigos.
- Levitação + tiros: alvos no ar ficam expostos e ainda sofrem dano de queda.

### Furtividade
Os inimigos já estão na fase e só reagem ao que veem ou ouvem. Agachado você demora mais para ser visto e quase não faz barulho. Correr, atirar e explodir coisas atrai quem estiver por perto. Cães dormindo só acordam com barulho ou com você encostado.

## Computadores mais fracos
Em **Configurações > Vídeo**, reduza *Qualidade* e *Resolução interna*, e use *Limite de FPS*. Se a imagem estiver escura, aumente o *Brilho*.

## Abrir e editar o projeto
1. Instale o [Unity Hub](https://unity.com/download), entre com uma conta (a licença Personal é gratuita) e instale a Unity **6000.3.31f1** para Windows.
2. No Hub, use *Add project from disk* e escolha a pasta do projeto (a que contém `Assets`). Se a versão não estiver instalada, o Hub oferece a instalação.
3. Espere a primeira abertura: a Unity baixa os pacotes e importa os recursos, o que pode levar alguns minutos.
4. O menu do jogo abre sozinho. Aperte **Play**. Também dá para abrir `Level01` ou `Level02` em `Assets/Scenes` e apertar Play direto na fase.
5. Para gerar o seu executável, use **Abyssal > 9. Gerar executável Windows x64**. Ele sai em `Builds/Windows`, que o Git ignora.

A pasta `Jogo/` guarda a versão publicada. Só a atualize ao publicar uma versão nova, com **Abyssal > 10. Atualizar o jogo pronto**: cada atualização aumenta o tamanho do repositório.

### Alterar atributos
Tudo fica em `Assets/ScriptableObjects` e pode ser editado no Inspector, sem programar:

| Arquivo | O que controla |
|---|---|
| `Jogador` | vida, mana, velocidades, salto, agachamento |
| `Revolver`, `Escopeta`, `Fuzil` | dano, headshot, cadência, recarga, dispersão, recuo |
| `Descarga Abissal`, `Mare Gravitacional`, `Zero Abissal` | custo de mana, dano, alcance, duração, recarga |
| `Deformado`, `Atirador`, `Executor`, `Cao Abissal`, `Inchado` | vida, velocidade, dano, percepção, itens deixados |
| `Kit Medico`, `Pocao de Mana`, `Balas de Revolver`, `Cartuchos`, `Balas de Fuzil` | quantidade recebida e limite carregado |

Depois gere o jogo pelo menu **Abyssal > 9**.

### Alterar os mapas
As fases são montadas por código em `Assets/Editor/SceneLevel01.cs` e `SceneLevel02.cs`, com o kit `LevelKit.cs`. O menu **Abyssal > 5** ou **6** refaz a cena. Você também pode editar a cena à mão, mas **refazer pelo menu apaga as edições manuais dela**.

### Refazer os recursos (opcional)
Com o Blender 5.x: `blender -b --factory-startup --python ArtSource/build_models.py` (e `build_textures.py`, `build_audio.py`). Depois, menus **Abyssal > 2** e **3**.

## Testes automáticos
```
Jogo\ABYSSAL.exe -screen-fullscreen 0 -autotest arena -testout C:\pasta
```
Modos: `items`, `arena`, `level1`, `level2`, `menu`, `ending`, `perf`, `reload`, `blast`, `rifle`, `stealth`, `ghost`, `tour0`, `tour1`, `tour2`. O resultado sai em `<modo>_relatorio.txt`, com capturas de tela. Testes não alteram seu salvamento nem suas configurações.

## Dependências e licenças
Veja [Docs/LICENCAS_E_FONTES.md](Docs/LICENCAS_E_FONTES.md).

## Problemas conhecidos
Veja [TODO.md](TODO.md).
