using System;
using System.Collections.Generic;
using TMPro;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Settings: sound sliders on the left, graphics on the right. Opened from the main menu (with the
    /// language button) and from the pause screen. Every change applies and is saved at once.
    /// </summary>
    public class SettingsScreen : OverlayScreen
    {
        private bool canChangeLanguage;

        public static void Open(TMP_FontAsset font, bool canChangeLanguage, Action onClosed = null)
        {
            var screen = Create<SettingsScreen>(font, onClosed);
            screen.canChangeLanguage = canChangeLanguage;
            screen.Build();
        }

        // Redraws everything, so a changed value (or language) shows straight away.
        private void Build()
        {
            for (int i = page.childCount - 1; i >= 0; i--)
            {
                page.GetChild(i).gameObject.SetActive(false);
                Destroy(page.GetChild(i).gameObject);
            }
            bool fil = Filipino;
            Label(page, fil ? "Mga Setting" : "Settings", 0.05f, 0.88f, 0.95f, 0.98f, 70f);

            // ---- sound ----
            Label(page, fil ? "Tunog" : "Sound", 0.04f, 0.78f, 0.48f, 0.86f, 52f).color = Gold;
            Slider(Left, 0.69f, fil ? "Lahat" : "Master", GameSettings.MasterVolume, 0f, 1f, v => GameSettings.MasterVolume = v);
            Group(0.60f, fil ? "Musika" : "Music", SoundGroup.Music);
            Group(0.51f, fil ? "Paligid" : "Ambience", SoundGroup.Ambience);
            Group(0.42f, "Effects", SoundGroup.Effects);
            Group(0.33f, fil ? "Panggulat" : "Jumpscares", SoundGroup.Jumpscare);
            Label(page, fil ? "May mga palatandaang naririnig. Huwag patayin ang Effects."
                            : "Some clues are sounds. Keep Effects audible.",
                  0.04f, 0.2f, 0.48f, 0.3f, 28f).color = new Color(0.7f, 0.68f, 0.62f);

            // ---- graphics ----
            Label(page, fil ? "Grapiko" : "Graphics", 0.52f, 0.78f, 0.96f, 0.86f, 52f).color = Gold;
            string[] qualities = fil ? new[] { "Mababa", "Katamtaman", "Mataas" } : new[] { "Low", "Medium", "High" };
            Choice(0.69f, fil ? "Kalidad" : "Quality", qualities[GameSettings.Quality],
                   () => GameSettings.Quality = (GameSettings.Quality + 1) % 3);
            Choice(0.60f, "Frame rate", GameSettings.FrameRate + " FPS",
                   () => GameSettings.FrameRate = GameSettings.FrameRate == 30 ? 60 : 30);
            Choice(0.51f, fil ? "Lumang tape" : "Old-tape filter", OnOff(GameSettings.VhsFilter),
                   () => GameSettings.VhsFilter = !GameSettings.VhsFilter);
            Slider(Right, 0.42f, fil ? "Liwanag" : "Brightness", GameSettings.Brightness,
                   GameSettings.MinBrightness, GameSettings.MaxBrightness, v => GameSettings.Brightness = v);

            // Phones always run full screen at their own size.
            if (!Application.isMobilePlatform)
            {
                Choice(0.33f, "Fullscreen", OnOff(Screen.fullScreen), () => Screen.fullScreen = !Screen.fullScreen);
                Choice(0.24f, "Resolution", Screen.width + " x " + Screen.height, NextResolution);
            }

            // ---- bottom ----
            if (canChangeLanguage && GameManager.Instance != null && GameManager.Instance.IsReady)
            {
                GameManager gm = GameManager.Instance;
                string current = UiText.Get(gm.Language == UiText.English ? K.LangEnglish : K.LangFilipino);
                WoodButton(page, UiText.Get(K.MenuLanguage, current), 0.14f, 0.04f, 0.48f, 0.15f, () =>
                {
                    gm.SetLanguage(gm.Language == UiText.English ? UiText.Filipino : UiText.English);
                    Build();
                });
                WoodButton(page, fil ? "Bumalik" : "Back", 0.52f, 0.04f, 0.86f, 0.15f, Close);
            }
            else WoodButton(page, fil ? "Bumalik" : "Back", 0.33f, 0.04f, 0.67f, 0.15f, Close);
        }

        private const float Left = 0.04f, Right = 0.52f;   // where the two columns start

        private static readonly Color Gold = new Color(0.9f, 0.75f, 0.3f);

        private static string OnOff(bool on) => on ? (Filipino ? "Bukas" : "On") : (Filipino ? "Sarado" : "Off");

        // Screen size changes land a frame later, so redraw after a moment to show the new value.
        private void NextResolution()
        {
            var sizes = new List<Vector2Int>();
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (r.width >= 1024 && !sizes.Contains(size)) sizes.Add(size);
            }
            if (sizes.Count == 0) return;
            Vector2Int next = sizes[(sizes.IndexOf(new Vector2Int(Screen.width, Screen.height)) + 1) % sizes.Count];
            Screen.SetResolution(next.x, next.y, Screen.fullScreenMode);
        }

        // A button that steps through the values of one setting.
        private void Choice(float y, string name, string value, Action change)
        {
            Label(page, name, 0.52f, y, 0.72f, y + 0.075f, 36f, TextAlignmentOptions.MidlineLeft);
            WoodButton(page, value, 0.73f, y, 0.96f, y + 0.075f, () =>
            {
                change();
                Build();
                StartCoroutine(RedrawNextFrame());
            });
        }

        private System.Collections.IEnumerator RedrawNextFrame()
        {
            yield return null;
            yield return null;
            Build();
        }

        private void Group(float y, string name, SoundGroup group) =>
            Slider(Left, y, name, GameSettings.GetVolume(group), 0f, 1f, v => GameSettings.SetVolume(group, v));

        // Name, bar and percentage, starting at x (the left or the right column).
        private void Slider(float x, float y, string name, float value, float min, float max, Action<float> changed)
        {
            Label(page, name, x, y, x + 0.15f, y + 0.075f, 36f, TextAlignmentOptions.MidlineLeft);

            Image touch = Box("Slider", page, x + 0.15f, y, x + 0.33f, y + 0.075f, new Color(0f, 0f, 0f, 0f));
            Box("Track", touch.transform, 0f, 0.4f, 1f, 0.6f, new Color(0.25f, 0.23f, 0.2f, 1f)).raycastTarget = false;
            RectTransform fillArea = Place(new GameObject("FillArea", typeof(RectTransform)), touch.transform, 0f, 0.4f, 1f, 0.6f);
            Image fill = Box("Fill", fillArea, 0f, 0f, 1f, 1f, Gold);
            fill.raycastTarget = false;
            RectTransform handleArea = Place(new GameObject("HandleArea", typeof(RectTransform)), touch.transform, 0f, 0f, 1f, 1f);
            Image handle = Box("Handle", handleArea, 0f, 0.1f, 0f, 0.9f, new Color(0.95f, 0.92f, 0.82f, 1f));
            handle.rectTransform.sizeDelta = new Vector2(28f, 0f);

            var slider = touch.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min; slider.maxValue = max;
            slider.SetValueWithoutNotify(value);

            TMP_Text percent = Label(page, Percent(value), x + 0.34f, y, x + 0.45f, y + 0.075f, 40f, TextAlignmentOptions.MidlineRight);
            percent.enableAutoSizing = false; percent.fontSize = 36f; percent.textWrappingMode = TextWrappingModes.NoWrap;
            slider.onValueChanged.AddListener(v => { changed(v); percent.text = Percent(v); });
        }

        private static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";
    }
}
