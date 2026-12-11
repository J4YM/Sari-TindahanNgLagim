using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Applies the Brightness setting to the whole screen: a see-through black sheet to darken, or a
    /// brightening sheet above 100%. Created by itself and kept for the whole game. Costs nothing at 100%.
    /// </summary>
    public class BrightnessOverlay : MonoBehaviour
    {
        private Canvas canvas;
        private Image sheet;
        private Material brighten;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("BrightnessOverlay", typeof(Canvas));
            DontDestroyOnLoad(go);
            go.AddComponent<BrightnessOverlay>();
        }

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1100;   // above everything, so menus and the game look alike

            var go = new GameObject("Sheet", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            sheet = go.GetComponent<Image>();
            sheet.raycastTarget = false;   // never blocks a tap

            Shader shader = Resources.Load<Shader>("Shaders/Brighten");
            if (shader != null) brighten = new Material(shader);
        }

        private void LateUpdate()
        {
            float b = GameSettings.Brightness;
            canvas.enabled = !Mathf.Approximately(b, 1f);
            if (!canvas.enabled) return;

            if (b < 1f)
            {
                sheet.material = null;
                sheet.color = new Color(0f, 0f, 0f, 1f - b);
            }
            else if (brighten != null)
            {
                sheet.material = brighten;
                sheet.color = new Color(b - 1f, b - 1f, b - 1f, 1f);
            }
        }
    }
}
