using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Abyssal
{
    /// <summary>Telas de menu montadas sob demanda.</summary>
    public class MenuScreens : MonoBehaviour
    {
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), TL = new Vector2(0f, 1f), Bot = new Vector2(0.5f, 0f);
        RectTransform page; Action back; InputActionRebindingExtensions.RebindingOperation rebinding;

        public void Clear()
        {
            rebinding?.Cancel(); rebinding = null; back = null;
            if (page != null) Destroy(page.gameObject);
            page = null;
        }

        RectTransform Open(float dark)
        {
            var keep = back; Clear(); back = keep;
            page = UiKit.Fill("Tela", transform);
            var i = UiKit.Img(page, new Color(0.004f, 0.014f, 0.02f, dark)); i.raycastTarget = true;
            return page;
        }
        RectTransform Box(Vector2 size, Vector2 pos) { var r = UiKit.At("Caixa", page, Mid, pos, size); UiKit.Img(r, Color.white, "ui_panel", true); return r; }
        void Title(string s, float y = -90f, int size = 74) => UiKit.Label(UiKit.At("Titulo", page, Top, new Vector2(0f, y), new Vector2(1600f, 110f)), s, size, UiKit.Brass, TextAnchor.MiddleCenter, true);

        // ---------------------------------------------------------------- principal
        public void Main()
        {
            Open(0f);
            UiKit.Label(UiKit.At("Logo", page, TL, new Vector2(120f, -110f), new Vector2(1000f, 190f)), "ABYSSAL", 190, UiKit.Brass, TextAnchor.MiddleLeft, true);
            UiKit.Label(UiKit.At("Sub", page, TL, new Vector2(130f, -300f), new Vector2(1000f, 44f)), "4.000 metros abaixo. Ninguém virá.", 38, UiKit.Teal);
            var s = SaveSystem.Current; float y = -390f;
            Button Add(string t, UnityEngine.Events.UnityAction a) { var b = UiKit.Btn(page, t, TL, new Vector2(120f, y), new Vector2(430f, 74f), a); y -= 88f; return b; }
            Add("NOVO JOGO", () => { if (s.hasRun && s.checkpoint != "") Confirm("Iniciar um novo jogo apaga o progresso salvo. Continuar?", GameManager.I.NewGame, Main); else GameManager.I.NewGame(); });
            Add("CONTINUAR", GameManager.I.Continue).interactable = s.hasRun;
            Add("SELEÇÃO DE FASE", LevelSelect);
            Add("CONFIGURAÇÕES", () => Settings(Main, 0));
            Add("CRÉDITOS", Credits);
            Add("SAIR", Application.Quit);
        }

        void Confirm(string text, Action yes, Action no)
        {
            Open(0.75f); var b = Box(new Vector2(1000f, 320f), Vector2.zero);
            UiKit.Label(UiKit.At("Texto", b, Top, new Vector2(0f, -60f), new Vector2(900f, 80f)), text, 34, UiKit.Paper, TextAnchor.MiddleCenter);
            UiKit.Btn(b, "SIM", Bot, new Vector2(-180f, 46f), new Vector2(300f, 74f), () => yes());
            UiKit.Btn(b, "NÃO", Bot, new Vector2(180f, 46f), new Vector2(300f, 74f), () => no());
        }

        void LevelSelect()
        {
            Open(0.7f); Title("SELEÇÃO DE FASE"); var s = SaveSystem.Current;
            void Card(float x, string n, string d, bool on, UnityEngine.Events.UnityAction a)
            {
                var c = Box(new Vector2(560f, 380f), new Vector2(x, 10f));
                UiKit.Label(UiKit.At("N", c, Top, new Vector2(0f, -40f), new Vector2(520f, 60f)), n, 44, UiKit.Brass, TextAnchor.MiddleCenter, true);
                UiKit.Label(UiKit.At("D", c, Top, new Vector2(0f, -110f), new Vector2(520f, 110f)), d, 30, UiKit.Paper, TextAnchor.UpperCenter);
                UiKit.Btn(c, on ? "JOGAR" : "BLOQUEADA", Bot, new Vector2(0f, 36f), new Vector2(340f, 74f), a).interactable = on;
            }
            Card(-600f, "SETOR 01", "Complexo de\nPesquisa Pelágica", true, () => GameManager.I.StartLevel(1));
            Card(0f, "SETOR 02", "Estação de\nEvacuação Hadal", s.highestLevel >= 2, () => GameManager.I.StartLevel(2));
            Card(600f, "ARENA", "Teste de armas,\npoderes e inimigos", true, () => GameManager.I.Load(GameManager.Arena));
            UiKit.Label(UiKit.At("Nota", page, Bot, new Vector2(0f, 190f), new Vector2(1500f, 40f)), "Iniciar uma fase por aqui substitui o checkpoint atual.", 28, UiKit.Dim, TextAnchor.MiddleCenter);
            UiKit.Btn(page, "VOLTAR", Bot, new Vector2(0f, 90f), new Vector2(340f, 74f), Main);
        }

        void Credits()
        {
            Open(0.8f); Title("CRÉDITOS");
            UiKit.Label(UiKit.At("T", page, Mid, new Vector2(0f, 20f), new Vector2(1500f, 560f)),
                "ABYSSAL\n\nConceito e direção: Paulo\nProgramação, design, modelos, texturas e áudio:\ndesenvolvidos com Claude Code\n\nModelos, texturas, animações e sons são originais,\ngerados proceduralmente para este projeto.\n\nFontes: VT323 e Limelight (SIL Open Font License)\nFeito com Unity",
                34, UiKit.Paper, TextAnchor.MiddleCenter);
            UiKit.Btn(page, "VOLTAR", Bot, new Vector2(0f, 90f), new Vector2(340f, 74f), Main);
        }

        // ---------------------------------------------------------------- jogo
        public void Pause()
        {
            Open(0.72f); Title("PAUSADO"); float y = 170f; bool sandbox = LevelManager.I != null && LevelManager.I.sandbox;
            void Add(string t, UnityEngine.Events.UnityAction a) { UiKit.Btn(page, t, Mid, new Vector2(0f, y), new Vector2(520f, 74f), a); y -= 90f; }
            Add("CONTINUAR", () => GameManager.I.SetPause(false));
            if (!sandbox) Add("ÚLTIMO CHECKPOINT", GameManager.I.ReloadCheckpoint);
            Add("REINICIAR FASE", () => Confirm("Reiniciar a fase do começo?", GameManager.I.RestartLevel, Pause));
            Add("CONFIGURAÇÕES", () => Settings(Pause, 0));
            Add("MENU PRINCIPAL", () => Confirm("Voltar ao menu? O progresso desde o último checkpoint será perdido.", GameManager.I.ToMenu, Pause));
        }

        public void Death()
        {
            Open(0.6f);
            UiKit.Label(UiKit.At("Morte", page, Mid, new Vector2(0f, 190f), new Vector2(1600f, 140f)), "O ABISMO TE RECLAMOU", 92, UiKit.Red, TextAnchor.MiddleCenter, true);
            UiKit.Btn(page, "TENTAR DE NOVO", Mid, new Vector2(0f, 10f), new Vector2(520f, 78f), GameManager.I.ReloadCheckpoint);
            UiKit.Btn(page, "REINICIAR FASE", Mid, new Vector2(0f, -86f), new Vector2(520f, 78f), GameManager.I.RestartLevel);
            UiKit.Btn(page, "MENU PRINCIPAL", Mid, new Vector2(0f, -182f), new Vector2(520f, 78f), GameManager.I.ToMenu);
        }

        static string Clock(float t) => string.Format("{0:00}:{1:00}", Mathf.FloorToInt(t / 60f), Mathf.FloorToInt(t % 60f));

        void StatTable(RectTransform b, RunStats s, int enemies, int secrets)
        {
            string[,] rows = {
                { "Tempo", Clock(s.time) }, { "Inimigos eliminados", s.kills + " / " + enemies }, { "Headshots", s.headshots.ToString() }, { "Precisão", Mathf.RoundToInt(s.Accuracy * 100f) + "%" },
                { "Dano recebido", Mathf.RoundToInt(s.damageTaken).ToString() }, { "Poderes utilizados", s.powersUsed.ToString() }, { "Segredos encontrados", s.secrets + " / " + secrets }, { "Mortes", s.deaths.ToString() } };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = -46f - i * 52f;
                UiKit.Label(UiKit.At("R" + i, b, TL, new Vector2(60f, y), new Vector2(500f, 46f)), rows[i, 0], 36, UiKit.Paper);
                UiKit.Label(UiKit.At("V" + i, b, new Vector2(1f, 1f), new Vector2(-60f, y), new Vector2(300f, 46f)), rows[i, 1], 36, UiKit.Brass, TextAnchor.MiddleRight);
            }
        }

        public const int SecretsPerLevel = 3;
        public void Results(RunStats s, int level)
        {
            Open(0.85f); Title("SETOR 0" + level + " CONCLUÍDO");
            StatTable(Box(new Vector2(900f, 500f), new Vector2(0f, 10f)), s, GameManager.EnemiesIn(level), SecretsPerLevel);
            UiKit.Btn(page, "CONTINUAR A DESCIDA", Bot, new Vector2(0f, 100f), new Vector2(560f, 78f), GameManager.I.Continue);
        }
        public void Final(RunStats s)
        {
            Open(1f); Title("VOCÊ EMERGIU");
            UiKit.Label(UiKit.At("F", page, Top, new Vector2(0f, -200f), new Vector2(1500f, 50f)), "A superfície não sabe o que está subindo com você.", 36, UiKit.Teal, TextAnchor.MiddleCenter);
            StatTable(Box(new Vector2(900f, 500f), new Vector2(0f, -20f)), s, 75, SecretsPerLevel * 2);
            UiKit.Btn(page, "MENU PRINCIPAL", Bot, new Vector2(0f, 80f), new Vector2(520f, 78f), GameManager.I.ToMenu);
        }

        // ---------------------------------------------------------------- opções
        public void Settings(Action onBack, int tab)
        {
            Open(0.88f); back = onBack; Title("CONFIGURAÇÕES", -50f, 60);
            string[] tabs = { "JOGO", "VÍDEO", "ÁUDIO", "CONFORTO", "CONTROLES" };
            for (int i = 0; i < tabs.Length; i++) { int k = i; var b = UiKit.Btn(page, tabs[i], Top, new Vector2((i - 2) * 290f, -170f), new Vector2(276f, 60f), () => Settings(onBack, k), 32); if (i == tab) b.GetComponentInChildren<Text>().color = UiKit.Brass; }
            var box = Box(new Vector2(tab == 4 ? 1640f : 940f, 660f), new Vector2(0f, -40f));
            var s = GameSettings.I; float y = -44f; Vector2 P() { var p = new Vector2(60f, y); y -= 62f; return p; }
            string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
            switch (tab)
            {
                case 0:
                    UiKit.Slider(box, "Sensibilidade", P(), 0.1f, 4f, s.sensitivity, v => v.ToString("0.00"), v => s.sensitivity = v);
                    UiKit.Slider(box, "Campo de visão", P(), 70f, 110f, s.fov, v => v.ToString("0") + "°", v => s.fov = v, true);
                    UiKit.Toggle(box, "Inverter eixo Y", P(), s.invertY, v => s.invertY = v);
                    UiKit.Toggle(box, "Hitmarkers", P(), s.hitmarkers, v => s.hitmarkers = v);
                    UiKit.Choice(box, "Violência", P(), new[] { "SEM SANGUE", "REDUZIDA", "COMPLETA" }, s.gore <= 0f ? 0 : s.gore < 1f ? 1 : 2, i => s.gore = i * 0.5f);
                    break;
                case 1:
                    UiKit.Choice(box, "Resolução interna", P(), GameSettings.InternalNames, s.internalRes, i => { s.internalRes = i; GameSettings.Apply(); });
                    UiKit.Choice(box, "Qualidade", P(), new[] { "BAIXA", "MÉDIA", "ALTA" }, s.quality, i => { s.quality = i; GameSettings.Apply(); });
                    UiKit.Toggle(box, "Tela cheia", P(), s.fullscreen, v => { s.fullscreen = v; GameSettings.Apply(); });
                    UiKit.Toggle(box, "Sincronização vertical", P(), s.vsync, v => { s.vsync = v; GameSettings.Apply(); });
                    int[] lim = { 0, 60, 120, 165 };
                    UiKit.Choice(box, "Limite de FPS", P(), new[] { "SEM LIMITE", "60", "120", "165" }, Mathf.Max(0, Array.IndexOf(lim, s.fpsLimit)), i => { s.fpsLimit = lim[i]; GameSettings.Apply(); });
                    UiKit.Toggle(box, "Dithering", P(), s.dithering, v => { s.dithering = v; GameSettings.Apply(); });
                    UiKit.Slider(box, "Brilho", P(), 0.6f, 1.8f, s.brightness, Pct, v => { s.brightness = v; GameSettings.Apply(); });
                    break;
                case 2:
                    UiKit.Slider(box, "Volume geral", P(), 0f, 1f, s.master, Pct, v => { s.master = v; GameSettings.Apply(); });
                    UiKit.Slider(box, "Efeitos", P(), 0f, 1f, s.sfx, Pct, v => s.sfx = v);
                    UiKit.Slider(box, "Ambiente", P(), 0f, 1f, s.ambience, Pct, v => { s.ambience = v; GameSettings.Apply(); });
                    UiKit.Slider(box, "Interface e confirmação", P(), 0f, 1f, s.ui, Pct, v => s.ui = v);
                    break;
                case 3:
                    UiKit.Toggle(box, "Tremor de câmera", P(), s.screenShake, v => s.screenShake = v);
                    UiKit.Toggle(box, "Balanço da cabeça", P(), s.headBob, v => s.headBob = v);
                    UiKit.Toggle(box, "Hitstop", P(), s.hitstop, v => s.hitstop = v);
                    UiKit.Toggle(box, "Clarões intensos", P(), s.flashes, v => s.flashes = v);
                    break;
                case 4: Controls(box, onBack); break;
            }
            UiKit.Btn(page, "VOLTAR", Bot, new Vector2(0f, 60f), new Vector2(340f, 74f), () => { GameSettings.Save(); onBack(); });
        }

        void Controls(RectTransform box, Action onBack)
        {
            var list = GameInput.Rebindable;
            for (int i = 0; i < list.Count; i++)
            {
                var (label, action, index) = list[i]; int col = i / 10, row = i % 10;
                var pos = new Vector2(44f + col * 780f, -32f - row * 53f);
                UiKit.Label(UiKit.At("L" + i, box, TL, pos, new Vector2(380f, 47f)), label, 30, UiKit.Paper);
                Text t = null;
                var b = UiKit.Btn(box, GameInput.KeyName(action, index), TL, pos + new Vector2(390f, 0f), new Vector2(330f, 47f), () => Rebind(action, index, t), 28);
                t = b.GetComponentInChildren<Text>();
            }
            UiKit.Btn(box, "RESTAURAR PADRÃO", Bot, new Vector2(0f, 24f), new Vector2(420f, 56f), () => { GameInput.ResetBindings(); Settings(onBack, 4); }, 30);
        }

        void Rebind(InputAction a, int index, Text t)
        {
            if (rebinding != null) return;
            t.text = "PRESSIONE...";
            a.Disable();
            void Done() { rebinding?.Dispose(); rebinding = null; a.Enable(); if (t != null) t.text = GameInput.KeyName(a, index); }
            rebinding = a.PerformInteractiveRebinding(index).WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Pointer>/position")
                .WithCancelingThrough("<Keyboard>/escape").OnMatchWaitForAnother(0.08f).OnCancel(_ => Done()).OnComplete(_ => { Done(); GameInput.SaveBindings(); }).Start();
        }

        void Update()
        {
            if (page == null || rebinding != null || back == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !TimeController.Paused) { var b = back; GameSettings.Save(); b(); }
        }
    }
}
