using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Abyssal
{
    /// <summary>Cria o canvas persistente e alterna entre HUD e telas.</summary>
    public class UiRoot : MonoBehaviour
    {
        public HudController Hud { get; private set; }
        MenuScreens menus;
        Image fader; Text loading;

        public static UiRoot Create(Transform parent)
        {
            var go = new GameObject("Interface") { layer = 5 };
            go.transform.SetParent(parent);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 100; c.pixelPerfect = false;
            var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            var es = new GameObject("Eventos"); es.transform.SetParent(parent); es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var u = go.AddComponent<UiRoot>();
            u.Build();
            return u;
        }

        void Build()
        {
            Hud = UiKit.Fill("HUD", transform).gameObject.AddComponent<HudController>();
            Hud.Build();
            menus = UiKit.Fill("Telas", transform).gameObject.AddComponent<MenuScreens>();
            var f = UiKit.Fill("Transicao", transform);
            fader = UiKit.Img(f, new Color(0f, 0f, 0f, 0f));
            loading = UiKit.Label(UiKit.At("Carregando", f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 80f)), "DESCENDO...", 46, UiKit.Brass, TextAnchor.MiddleCenter, true);
            loading.enabled = false;
        }

        public void SceneChanged(string scene, bool gameplay)
        {
            Hud.gameObject.SetActive(gameplay);
            menus.Clear();
            if (scene == GameManager.Menu) menus.Main();
        }
        public void HideAll() { menus.Clear(); Hud.gameObject.SetActive(false); }
        public void ShowPause(bool on) { if (on) menus.Pause(); else menus.Clear(); }
        public void ShowDeath() => menus.Death();
        public void ShowResults(RunStats s, int level) { Hud.gameObject.SetActive(false); BringMenusFront(true); menus.Results(s, level); }
        public void ShowFinal(RunStats s) { Hud.gameObject.SetActive(false); BringMenusFront(true); menus.Final(s); }
        void BringMenusFront(bool front) { if (front) menus.transform.SetAsLastSibling(); else fader.transform.SetAsLastSibling(); }
        public void SetLoading(bool on) => loading.enabled = on;

        public IEnumerator Fade(float target, float time)
        {
            BringMenusFront(false);
            float from = fader.color.a;
            for (float t = 0f; t < time; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) { fader.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, target, t / time)); yield return null; }
            fader.color = new Color(0f, 0f, 0f, target);
        }
    }
}
