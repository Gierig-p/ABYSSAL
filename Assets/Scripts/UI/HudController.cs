using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Abyssal
{
    /// <summary>HUD de jogo: barras, munição, mira dinâmica, hitmarkers, dano direcional e avisos.</summary>
    public class HudController : MonoBehaviour
    {
        class Bar { public RectTransform fill, lag; public Image fillImg; public RectTransform root; public float shown = 1f, lagV = 1f, shake; public Text value; public Color color; public float flash; }
        class Dir { public RectTransform r; public Image img; public Vector3 from; public float t; }
        Bar hp, mp; PlayerRig rig;
        Image powerIcon, powerCool, weaponIcon, reloadFill, vignette, healFlash; RectTransform reloadRoot; Text powerName, medkits, potions, mag, reserve, lowAmmo, prompt, objective, area, powerKeys;
        readonly RectTransform[] cross = new RectTransform[4]; readonly Image[] crossImg = new Image[4]; Image dot;
        readonly RectTransform[] hit = new RectTransform[4]; readonly Image[] hitImg = new Image[4]; float hitT = 1f, hitScale = 1f, hitDur = 0.18f; Color hitColor; Image hitRing; bool ringOn; int hitPriority;
        readonly Dir[] dirs = new Dir[5]; int nextDir;
        readonly List<Text> notes = new List<Text>(); readonly List<float> noteT = new List<float>(); string lastNote; float lastNoteTime;
        float vig, healT, areaT = 9f, objT = 9f, crossGap; Color healColor; int lastHp = -1, lastMp = -1;
        RectTransform frame;

        public void Build()
        {
            vignette = UiKit.Img(UiKit.Fill("Vinheta", transform), new Color(0.6f, 0f, 0f, 0f), "vignette");
            healFlash = UiKit.Img(UiKit.Fill("Cura", transform), new Color(0f, 0f, 0f, 0f), "vignette");
            var tl = new Vector2(0f, 1f); var br = new Vector2(1f, 0f); var mid = new Vector2(0.5f, 0.5f);

            frame = UiKit.At("Painel vital", transform, tl, new Vector2(28f, -26f), new Vector2(520f, 190f));
            UiKit.Img(frame, new Color(1f, 1f, 1f, 0.92f), "ui_panel", true);
            var pw = UiKit.At("Poder", frame, tl, new Vector2(20f, -20f), new Vector2(104f, 104f));
            UiKit.Img(pw, new Color(0.9f, 0.9f, 0.9f), "ui_socket");
            powerIcon = UiKit.Img(UiKit.At("Icone", pw, mid, Vector2.zero, new Vector2(80f, 80f)), Color.white, "icon_shock");
            powerCool = UiKit.Img(UiKit.At("Recarga", pw, mid, Vector2.zero, new Vector2(80f, 80f)), new Color(0f, 0f, 0f, 0.72f), "ui_white");
            powerCool.type = Image.Type.Filled; powerCool.fillMethod = Image.FillMethod.Vertical; powerCool.fillOrigin = 1;
            hp = MakeBar("Vida", new Vector2(140f, -24f), new Color(0.8f, 0.09f, 0.08f));
            mp = MakeBar("Mana", new Vector2(140f, -72f), new Color(0.13f, 0.44f, 0.92f));
            powerName = UiKit.Label(UiKit.At("Nome", frame, tl, new Vector2(24f, -138f), new Vector2(260f, 36f)), "", 26, UiKit.Teal);
            UiKit.Img(UiKit.At("Kit", frame, tl, new Vector2(300f, -130f), new Vector2(40f, 40f)), Color.white, "icon_medkit");
            medkits = UiKit.Label(UiKit.At("KitN", frame, tl, new Vector2(346f, -130f), new Vector2(50f, 40f)), "", 34, UiKit.Paper);
            UiKit.Img(UiKit.At("Pocao", frame, tl, new Vector2(404f, -130f), new Vector2(40f, 40f)), Color.white, "icon_potion");
            potions = UiKit.Label(UiKit.At("PocaoN", frame, tl, new Vector2(450f, -130f), new Vector2(50f, 40f)), "", 34, UiKit.Paper);

            var am = UiKit.At("Municao", transform, br, new Vector2(-28f, 26f), new Vector2(430f, 140f));
            UiKit.Img(am, new Color(1f, 1f, 1f, 0.92f), "ui_panel", true);
            weaponIcon = UiKit.Img(UiKit.At("Arma", am, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(168f, 84f)), UiKit.Paper, "icon_revolver");
            mag = UiKit.Label(UiKit.At("Pente", am, new Vector2(1f, 0.5f), new Vector2(-122f, 2f), new Vector2(110f, 100f)), "6", 92, UiKit.Paper, TextAnchor.MiddleRight);
            reserve = UiKit.Label(UiKit.At("Reserva", am, new Vector2(1f, 0.5f), new Vector2(-24f, -10f), new Vector2(92f, 60f)), "/24", 46, UiKit.Brass, TextAnchor.MiddleLeft);
            lowAmmo = UiKit.Label(UiKit.At("Aviso", transform, br, new Vector2(-34f, 174f), new Vector2(420f, 40f)), "", 32, UiKit.Red, TextAnchor.MiddleRight);

            reloadRoot = UiKit.At("Recarregando", transform, mid, new Vector2(0f, -74f), new Vector2(150f, 9f));
            UiKit.Img(reloadRoot, new Color(0f, 0f, 0f, 0.6f));
            var rf = UiKit.Rect("Barra", reloadRoot, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            reloadFill = UiKit.Img(rf, UiKit.Brass, "ui_white"); reloadFill.type = Image.Type.Filled; reloadFill.fillMethod = Image.FillMethod.Horizontal;

            dot = UiKit.Img(UiKit.At("Ponto", transform, mid, Vector2.zero, new Vector2(4f, 4f)), new Color(0.95f, 0.95f, 0.85f, 0.9f));
            for (int i = 0; i < 4; i++)
            {
                cross[i] = UiKit.At("Mira" + i, transform, mid, Vector2.zero, i < 2 ? new Vector2(4f, 11f) : new Vector2(11f, 4f));
                crossImg[i] = UiKit.Img(cross[i], new Color(0.95f, 0.95f, 0.85f, 0.85f));
                hit[i] = UiKit.At("Acerto" + i, transform, mid, Vector2.zero, new Vector2(5f, 19f));
                hitImg[i] = UiKit.Img(hit[i], new Color(1f, 1f, 1f, 0f));
                hit[i].pivot = mid; hit[i].localRotation = Quaternion.Euler(0f, 0f, 45f + 90f * i);
            }
            hitRing = UiKit.Img(UiKit.At("Anel", transform, mid, Vector2.zero, new Vector2(96f, 96f)), new Color(1f, 0f, 0f, 0f), "hit_burst");
            for (int i = 0; i < dirs.Length; i++)
            {
                var r = UiKit.At("Direcao" + i, transform, mid, Vector2.zero, new Vector2(210f, 60f)); r.pivot = mid;
                dirs[i] = new Dir { r = r, img = UiKit.Img(r, new Color(0.9f, 0.05f, 0.03f, 0f), "damage_arc"), t = 9f };
            }
            prompt = UiKit.Label(UiKit.At("Interacao", transform, mid, new Vector2(0f, -130f), new Vector2(900f, 50f)), "", 36, UiKit.Paper, TextAnchor.MiddleCenter);
            objective = UiKit.Label(UiKit.At("Objetivo", transform, new Vector2(1f, 1f), new Vector2(-34f, -30f), new Vector2(760f, 90f)), "", 32, UiKit.Paper, TextAnchor.UpperRight);
            area = UiKit.Label(UiKit.At("Area", transform, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1500f, 90f)), "", 62, UiKit.Brass, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 4; i++)
            {
                notes.Add(UiKit.Label(UiKit.At("Aviso" + i, transform, new Vector2(0.5f, 0f), new Vector2(0f, 190f + i * 42f), new Vector2(1000f, 42f)), "", 32, UiKit.Paper, TextAnchor.MiddleCenter));
                noteT.Add(9f);
            }
        }

        Bar MakeBar(string n, Vector2 pos, Color c)
        {
            var b = new Bar { color = c };
            b.root = UiKit.At(n, frame, new Vector2(0f, 1f), pos, new Vector2(356f, 38f));
            UiKit.Img(b.root, Color.white, "ui_bar", true);
            var inner = UiKit.Rect("Interno", b.root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, -16f));
            b.lag = UiKit.Rect("Atraso", inner, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero); UiKit.Img(b.lag, new Color(0.95f, 0.85f, 0.6f, 0.75f));
            b.fill = UiKit.Rect("Valor", inner, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero); b.fillImg = UiKit.Img(b.fill, c);
            b.value = UiKit.Label(UiKit.Fill("Texto", b.root), "100", 28, UiKit.Paper, TextAnchor.MiddleCenter);
            return b;
        }

        void OnEnable()
        {
            GameEvents.PlayerHitEnemy += OnHit; GameEvents.PlayerDamaged += OnDamaged; GameEvents.Notify += Note; GameEvents.ObjectiveChanged += OnObjective; GameEvents.AreaEntered += OnArea;
            rig = null; hitT = 1f; areaT = objT = 9f; vig = 0f;
            foreach (var n in notes) n.text = "";
            if (area != null) area.text = ""; if (objective != null) objective.text = "";
            foreach (var d in dirs) if (d != null) d.t = 9f;
        }
        void OnDisable() { GameEvents.PlayerHitEnemy -= OnHit; GameEvents.PlayerDamaged -= OnDamaged; GameEvents.Notify -= Note; GameEvents.ObjectiveChanged -= OnObjective; GameEvents.AreaEntered -= OnArea; Unbind(); }

        void Bind(PlayerRig r)
        {
            Unbind(); rig = r;
            rig.vitals.Healed += OnHeal; rig.vitals.ManaRestored += OnMana; rig.vitals.ManaDenied += OnDenied; rig.inventory.Collected += OnCollected; rig.abilities.Selected += OnPower;
            OnPower(rig.abilities.Current);
        }
        void Unbind()
        {
            if (rig == null) return;
            rig.vitals.Healed -= OnHeal; rig.vitals.ManaRestored -= OnMana; rig.vitals.ManaDenied -= OnDenied; rig.inventory.Collected -= OnCollected; rig.abilities.Selected -= OnPower; rig = null;
        }

        // ---- eventos ----
        void OnHit(DamageResult r)
        {
            if (!r.applied || !GameSettings.I.hitmarkers) return;
            int pr = r.killed ? (r.headshot ? 4 : 3) : r.headshot ? 2 : 1;
            // Um acerto comum não apaga o marcador de eliminação ainda visível.
            if (hitT < 0.45f && pr < hitPriority) return;
            hitPriority = pr; hitT = 0f; ringOn = pr == 4;
            hitColor = pr >= 3 ? new Color(1f, 0.1f, 0.07f) : pr == 2 ? new Color(1f, 0.86f, 0.12f) : Color.white;
            hitScale = pr == 4 ? 1.75f : pr == 3 ? 1.25f : pr == 2 ? 1.12f : 1f; hitDur = pr == 4 ? 0.42f : pr == 3 ? 0.32f : 0.18f;
            AudioManager.PlayUI(pr switch { 4 => "hit_headkill", 3 => "hit_kill", 2 => "hit_head", _ => "hit_normal" });
        }
        void OnDamaged(float a, Vector3 from)
        {
            vig = Mathf.Min(1f, vig + a / 32f); hp.shake = 1f;
            var d = dirs[nextDir]; nextDir = (nextDir + 1) % dirs.Length; d.from = from; d.t = 0f;
        }
        void OnHeal() { healT = 1f; healColor = new Color(0.25f, 0.9f, 0.35f); hp.flash = 1f; }
        void OnMana() { healT = 1f; healColor = new Color(0.2f, 0.55f, 1f); mp.flash = 1f; }
        void OnDenied() { mp.shake = 1f; }
        void OnCollected(ItemKind k, int n) { string s = GameAssets.I.Item(k).displayName; Note(k >= ItemKind.ShotgunPickup ? s.ToUpperInvariant() + " OBTIDO" : k >= ItemKind.RevolverAmmo ? "+" + n + " " + s : "+ " + s); }
        void OnPower(AbilityKind k)
        {
            var d = GameAssets.I.Ability(k);
            powerIcon.sprite = GameAssets.I.Icon(k == AbilityKind.Shock ? "icon_shock" : k == AbilityKind.Levitate ? "icon_levitate" : "icon_freeze");
            powerName.text = d.displayName; powerName.color = Color.Lerp(d.color, Color.white, 0.3f);
        }
        void OnObjective(string s) { objective.text = "OBJETIVO\n" + s; objT = 0f; }
        void OnArea(string s) { area.text = s.ToUpperInvariant(); areaT = 0f; }
        void Note(string s)
        {
            if (s == lastNote && Time.unscaledTime - lastNoteTime < 0.8f) return;
            lastNote = s; lastNoteTime = Time.unscaledTime;
            for (int i = notes.Count - 1; i > 0; i--) { notes[i].text = notes[i - 1].text; noteT[i] = noteT[i - 1]; }
            notes[0].text = s; noteT[0] = 0f;
        }

        // ---- atualização ----
        void Update()
        {
            if (PlayerRig.I == null) return;
            if (rig != PlayerRig.I) Bind(PlayerRig.I);
            float dt = Time.unscaledDeltaTime;
            var v = rig.vitals;
            UpdateBar(hp, v.Health / v.data.maxHealth, dt, ref lastHp, Mathf.CeilToInt(v.Health));
            UpdateBar(mp, v.Mana / v.data.maxMana, dt, ref lastMp, Mathf.FloorToInt(v.Mana));
            medkits.text = "x" + rig.inventory.Medkits; potions.text = "x" + rig.inventory.Potions;
            medkits.color = rig.inventory.Medkits > 0 ? UiKit.Paper : UiKit.Dim; potions.color = rig.inventory.Potions > 0 ? UiKit.Paper : UiKit.Dim;
            powerCool.fillAmount = rig.abilities.CooldownFraction(rig.abilities.Current);
            powerIcon.color = v.Mana >= GameAssets.I.Ability(rig.abilities.Current).manaCost ? Color.white : new Color(0.4f, 0.4f, 0.45f);
            UpdateWeapon(dt); UpdateCross(dt); UpdateHit(dt); UpdateOverlay(dt); UpdateText(dt);
        }

        void UpdateBar(Bar b, float k, float dt, ref int last, int val)
        {
            b.shown = Mathf.Lerp(b.shown, k, 1f - Mathf.Exp(-22f * dt));
            b.lagV = b.lagV > k ? Mathf.MoveTowards(b.lagV, k, dt * 0.45f) : k;
            b.fill.anchorMax = new Vector2(Mathf.Clamp01(b.shown), 1f); b.lag.anchorMax = new Vector2(Mathf.Clamp01(b.lagV), 1f);
            b.shake = Mathf.MoveTowards(b.shake, 0f, dt * 3.5f); b.flash = Mathf.MoveTowards(b.flash, 0f, dt * 1.6f);
            b.fill.parent.localPosition = new Vector3(Mathf.Sin(Time.unscaledTime * 70f) * 5f * b.shake, 0f, 0f) + (Vector3)((RectTransform)b.fill.parent.parent).rect.center;
            b.fillImg.color = Color.Lerp(b.color, Color.white, b.flash * 0.8f);
            if (val != last) { last = val; b.value.text = val.ToString(); }
        }

        void UpdateWeapon(float dt)
        {
            var w = rig.weapons.Active; if (w == null) return;
            weaponIcon.sprite = GameAssets.I.Icon(w.data.kind == WeaponKind.Revolver ? "icon_revolver" : "icon_shotgun");
            mag.text = w.Mag.ToString(); reserve.text = "/" + w.Reserve;
            bool low = w.Mag <= 2; mag.color = w.Mag == 0 ? UiKit.Red : low ? new Color(1f, 0.6f, 0.2f) : UiKit.Paper;
            float blink = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 9f);
            string msg = w.Reloading ? "" : w.Mag == 0 && w.Reserve == 0 ? "SEM MUNIÇÃO" : w.Mag == 0 ? "RECARREGUE [" + GameInput.KeyName(GameInput.Reload) + "]" : low || w.Mag + w.Reserve <= 6 ? "MUNIÇÃO BAIXA" : "";
            lowAmmo.text = msg; lowAmmo.color = new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, blink);
            if (reloadRoot.gameObject.activeSelf != w.Reloading) reloadRoot.gameObject.SetActive(w.Reloading);
            reloadFill.fillAmount = w.ReloadProgress;
        }

        void UpdateCross(float dt)
        {
            var w = rig.weapons.Active; if (w == null) return;
            // O tamanho da mira representa a dispersão real em pixels da tela.
            float px = Mathf.Tan(w.CurrentSpread * Mathf.Deg2Rad) / Mathf.Tan(rig.cam.cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 540f;
            crossGap = Mathf.Lerp(crossGap, 9f + px + w.Bloom * 15f, 1f - Mathf.Exp(-20f * dt));
            cross[0].anchoredPosition = new Vector2(0f, crossGap); cross[1].anchoredPosition = new Vector2(0f, -crossGap);
            cross[2].anchoredPosition = new Vector2(-crossGap, 0f); cross[3].anchoredPosition = new Vector2(crossGap, 0f);
            float a = v01(rig.vitals.Alive && !w.Reloading ? 0.85f : 0.2f);
            foreach (var c in crossImg) c.color = new Color(0.95f, 0.95f, 0.85f, a);
            dot.color = new Color(0.95f, 0.95f, 0.85f, a);
        }
        static float v01(float x) => Mathf.Clamp01(x);

        void UpdateHit(float dt)
        {
            if (hitT >= 1f) return;
            hitT = Mathf.Min(1f, hitT + dt / hitDur);
            float pop = hitT < 0.2f ? Mathf.Lerp(0.6f, 1.3f, hitT / 0.2f) : Mathf.Lerp(1.3f, 1f, (hitT - 0.2f) / 0.25f);
            float a = 1f - Mathf.Pow(hitT, 3f), off = 21f * hitScale * pop;
            for (int i = 0; i < 4; i++)
            {
                float ang = (45f + 90f * i) * Mathf.Deg2Rad;
                hit[i].anchoredPosition = new Vector2(-Mathf.Sin(ang), Mathf.Cos(ang)) * off;
                hit[i].localScale = new Vector3(hitScale, hitScale * pop, 1f);
                hitImg[i].color = new Color(hitColor.r, hitColor.g, hitColor.b, a);
            }
            hitRing.color = new Color(1f, 0.16f, 0.08f, ringOn ? a * 0.9f : 0f);
            hitRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.9f, 1f - Mathf.Pow(1f - hitT, 3f));
        }

        void UpdateOverlay(float dt)
        {
            float k = rig.vitals.Health / rig.vitals.data.maxHealth;
            float low = k < 0.35f && rig.vitals.Alive ? Mathf.Lerp(0.6f, 0.18f, k / 0.35f) * (0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4.5f)) : 0f;
            vig = Mathf.MoveTowards(vig, 0f, dt * 1.5f); healT = Mathf.MoveTowards(healT, 0f, dt * 1.4f);
            vignette.color = new Color(0.62f, 0.01f, 0.01f, Mathf.Clamp01(Mathf.Max(low, vig * 0.75f)));
            healFlash.color = new Color(healColor.r, healColor.g, healColor.b, healT * 0.4f);
            foreach (var d in dirs)
            {
                if (d.t > 1.3f) { if (d.img.color.a > 0f) d.img.color = Color.clear; continue; }
                d.t += dt;
                Vector3 l = rig.transform.InverseTransformPoint(d.from);
                float ang = Mathf.Atan2(l.x, l.z);
                d.r.anchoredPosition = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * 215f;
                d.r.localRotation = Quaternion.Euler(0f, 0f, -ang * Mathf.Rad2Deg);
                d.img.color = new Color(0.92f, 0.07f, 0.04f, Mathf.Clamp01(1.3f - d.t) * 0.9f);
            }
        }

        void UpdateText(float dt)
        {
            var t = rig.interaction.Target;
            prompt.text = t != null ? "[" + GameInput.KeyName(GameInput.Interact) + "]  " + t.Prompt : "";
            for (int i = 0; i < notes.Count; i++) { noteT[i] += dt; float a = Mathf.Clamp01(3f - noteT[i]); notes[i].color = new Color(UiKit.Paper.r, UiKit.Paper.g, UiKit.Paper.b, a * (i == 0 ? 1f : 0.7f)); }
            objT += dt; objective.color = new Color(UiKit.Paper.r, UiKit.Paper.g, UiKit.Paper.b, objT < 7f ? 1f : Mathf.Lerp(1f, 0.42f, (objT - 7f) / 1.5f));
            areaT += dt; float aa = Mathf.Clamp01(areaT / 0.6f) * Mathf.Clamp01(3.8f - areaT); area.color = new Color(UiKit.Brass.r, UiKit.Brass.g, UiKit.Brass.b, aa);
            area.enabled = !TimeController.Paused;
        }
    }
}
