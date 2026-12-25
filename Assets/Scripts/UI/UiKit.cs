using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Abyssal
{
    /// <summary>Fábrica de elementos de interface com o estilo retroindustrial do jogo.</summary>
    public static class UiKit
    {
        public static readonly Color Brass = new Color(0.86f, 0.68f, 0.34f), Paper = new Color(0.88f, 0.85f, 0.72f), Dim = new Color(0.56f, 0.58f, 0.52f),
            Panel = new Color(0.035f, 0.055f, 0.06f, 0.94f), Red = new Color(0.86f, 0.12f, 0.1f), Teal = new Color(0.25f, 0.78f, 0.78f);

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }
        public static RectTransform At(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size) => Rect(name, parent, anchor, anchor, anchor, pos, size);
        public static RectTransform Fill(string name, Transform parent) => Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        public static Image Img(RectTransform r, Color c, string sprite = null, bool sliced = false)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.color = c; i.raycastTarget = false;
            if (sprite != null) { i.sprite = GameAssets.I.Icon(sprite); if (sliced) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 0.34f; } }
            return i;
        }

        public static Text Label(RectTransform r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft, bool title = false, bool shadow = true)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = title ? GameAssets.I.titleFont : GameAssets.I.bodyFont;
            t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow) { var s = r.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0f, 0f, 0f, 0.85f); s.effectDistance = new Vector2(3f, -3f); }
            return t;
        }

        public static Button Btn(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick, int font = 40)
        {
            var r = At("Botao " + text, parent, anchor, pos, size);
            var img = Img(r, Color.white, "ui_button", true); img.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.normalColor = new Color(0.62f, 0.62f, 0.58f); cb.highlightedColor = new Color(1f, 0.86f, 0.55f); cb.selectedColor = cb.normalColor;
            cb.pressedColor = new Color(0.8f, 0.45f, 0.25f); cb.disabledColor = new Color(0.25f, 0.25f, 0.25f, 0.7f); cb.fadeDuration = 0.06f; b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(Fill("Texto", r), text, font, Paper, TextAnchor.MiddleCenter);
            b.onClick.AddListener(() => AudioManager.PlayUI("ui_click"));
            b.onClick.AddListener(onClick);
            r.gameObject.AddComponent<HoverSound>();
            return b;
        }

        public static void Slider(Transform parent, string label, Vector2 pos, float min, float max, float value, Func<float, string> fmt, Action<float> onChange, bool whole = false)
        {
            var row = At("Linha " + label, parent, new Vector2(0f, 1f), pos, new Vector2(820f, 46f));
            Label(At("Rotulo", row, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360f, 46f)), label, 30, Paper);
            var val = Label(At("Valor", row, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(110f, 46f)), fmt(value), 30, Brass, TextAnchor.MiddleRight);
            var track = At("Trilho", row, new Vector2(0f, 0.5f), new Vector2(370f, 0f), new Vector2(320f, 18f));
            var bg = Img(track, new Color(0.1f, 0.13f, 0.13f)); bg.raycastTarget = true;
            var fillArea = Fill("Area", track);
            var fill = Rect("Preenchimento", fillArea, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Img(fill, new Color(0.66f, 0.49f, 0.22f));
            var ha = Fill("AreaAlca", track);
            var handle = Rect("Alca", ha, Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 20f));
            var hi = Img(handle, Paper); hi.raycastTarget = true;
            var s = track.gameObject.AddComponent<Slider>();
            s.fillRect = fill; s.handleRect = handle; s.targetGraphic = hi; s.minValue = min; s.maxValue = max; s.wholeNumbers = whole; s.value = value;
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            s.onValueChanged.AddListener(v => { val.text = fmt(v); onChange(v); });
        }

        public static void Choice(Transform parent, string label, Vector2 pos, string[] options, int value, Action<int> onChange)
        {
            var row = At("Linha " + label, parent, new Vector2(0f, 1f), pos, new Vector2(820f, 46f));
            Label(At("Rotulo", row, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360f, 46f)), label, 30, Paper);
            int cur = Mathf.Clamp(value, 0, options.Length - 1);
            Text txt = null;
            var b = Btn(row, options[cur], new Vector2(0f, 0.5f), new Vector2(370f, 0f), new Vector2(320f, 44f), () => { cur = (cur + 1) % options.Length; txt.text = options[cur]; onChange(cur); }, 28);
            txt = b.GetComponentInChildren<Text>();
        }
        public static void Toggle(Transform parent, string label, Vector2 pos, bool value, Action<bool> onChange) => Choice(parent, label, pos, new[] { "DESLIGADO", "LIGADO" }, value ? 1 : 0, i => onChange(i == 1));
    }

    public class HoverSound : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData e) { var b = GetComponent<Button>(); if (b != null && b.interactable) AudioManager.PlayUI("ui_hover", 0.5f); }
    }
}
