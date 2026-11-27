using TMPro;
using Tindahan.Bestiary;
using Tindahan.Loc;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Builds the bestiary screen (creature list on the left, the selected page on the right)
    /// under a canvas object. Used by the menu scene and the game scene.
    /// </summary>
    public static class BestiaryUiBuilder
    {
        public static BestiaryScreen Build(RectTransform parent)
        {
            RectTransform host = RegisterSceneBuilder.NewRect("BestiaryScreen", parent, 0, 0, 1, 1);
            var screen = host.gameObject.AddComponent<BestiaryScreen>();

            RectTransform panel = RegisterSceneBuilder.NewPanel("BestiaryPanel", host, 0.04f, 0.05f, 0.96f, 0.95f);
            panel.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.04f, 0.99f);

            TMP_Text title = LocBind.Bind(RegisterSceneBuilder.NewText("Title", panel, "", 56, 0.03f, 0.88f, 0.6f, 0.98f), K.BestiaryTitle);
            title.alignment = TextAlignmentOptions.Left;
            TMP_Text progress = RegisterSceneBuilder.NewText("Progress", panel, "", 32, 0.55f, 0.88f, 0.97f, 0.98f);
            progress.alignment = TextAlignmentOptions.Right;

            // Left: one button per creature.
            RectTransform list = RegisterSceneBuilder.NewRect("List", panel, 0.03f, 0.1f, 0.30f, 0.86f);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8; layout.childForceExpandWidth = true; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            layout.childControlHeight = true; layout.childControlWidth = true;

            Button template = RegisterSceneBuilder.NewButton("EntryTemplate", panel, "Creature");
            template.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            template.GetComponentInChildren<TMP_Text>().fontSize = 34;
            template.gameObject.SetActive(false);

            // Right: the selected creature's page.
            RectTransform detailPanel = RegisterSceneBuilder.NewPanel("Detail", panel, 0.32f, 0.1f, 0.97f, 0.86f);
            detailPanel.GetComponent<Image>().color = new Color(0.1f, 0.12f, 0.1f, 1f);
            TMP_Text detail = RegisterSceneBuilder.NewText("DetailText", detailPanel, "", 30, 0.03f, 0.03f, 0.97f, 0.97f);
            detail.alignment = TextAlignmentOptions.TopLeft;
            detail.textWrappingMode = TextWrappingModes.Normal;
            detail.raycastTarget = false;

            Button back = LocBind.Bind(RegisterSceneBuilder.NewButton("Back", panel, ""), K.BestiaryBack);
            var rt = (RectTransform)back.transform;
            rt.anchorMin = new Vector2(0.03f, 0.015f); rt.anchorMax = new Vector2(0.30f, 0.09f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            back.GetComponentInChildren<TMP_Text>().fontSize = 34;
            UnityEventTools.AddPersistentListener(back.onClick, screen.Close);

            RegisterSceneBuilder.SetRef(screen, "panel", panel.gameObject);
            RegisterSceneBuilder.SetRef(screen, "listContainer", list);
            RegisterSceneBuilder.SetRef(screen, "buttonTemplate", template);
            RegisterSceneBuilder.SetRef(screen, "detailText", detail);
            RegisterSceneBuilder.SetRef(screen, "progressText", progress);

            panel.gameObject.SetActive(false);
            return screen;
        }
    }
}
