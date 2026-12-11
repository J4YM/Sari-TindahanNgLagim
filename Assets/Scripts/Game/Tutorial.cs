using System;
using System.Collections.Generic;
using TMPro;
using Tindahan.Customers;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Short how-to pop-ups, shown the FIRST time the player uses each mechanic on Night 1
    /// (serve, refuse, and every tool). The popup appears first; when the player presses OK, the action they
    /// pressed goes ahead. Nothing is paused (customers have no time limit now).
    /// Each tip is remembered, so it shows only once per run (a new game resets them).
    /// Usage, at the top of a button's method:   if (Tutorial.Intercept("serve", Serve)) return;
    /// </summary>
    public static class Tutorial
    {
        private struct Tip { public string TitleFil, TitleEn, TextFil, TextEn; }

        // Add a new tip here; its id is what you pass to Intercept.
        private static readonly Dictionary<string, Tip> Tips = new Dictionary<string, Tip>
        {
            ["serve"] = new Tip
            {
                TitleFil = "Pagbebenta", TitleEn = "Serving",
                TextFil = "Kapag mukhang ligtas ang customer, pindutin ang Ibenta. Kwentahin ang kabuuan ng order, tapos ibigay ang eksaktong sukli.\n\nMag-ingat: kapag halimaw ang nabentahan mo, mawawalan ka ng buhay.",
                TextEn = "When a customer seems safe, press Serve. Work out the order total, then give exact change.\n\nCareful: selling to a monster costs you a life."
            },
            ["register"] = new Tip
            {
                TitleFil = "Ang Kahera", TitleEn = "The Cash Register",
                TextFil = "1. Basahin ang ORDER sa resibo at kwentahin ang kabuuan sa isip.\n2. I-type ang kabuuan sa keypad at pindutin ang OK.\n3. Tingnan ang BAYAD ng customer, ibawas ang kabuuan, at i-type ang SUKLI. Pindutin ang OK.\n\nC = burahin lahat, < = burahin ang huli. Mag-ingat sa bote: may dagdag na deposito kapag iuuwi.",
                TextEn = "1. Read the ORDER on the receipt and work out the total in your head.\n2. Type the total on the keypad and press OK.\n3. Look at what the customer PAID, subtract the total, and type the CHANGE. Press OK.\n\nC = clear everything, < = delete the last digit. Watch the bottles: a take-out bottle adds a deposit."
            },
            ["refuse"] = new Tip
            {
                TitleFil = "Pagtanggi", TitleEn = "Refusing",
                TextFil = "Kapag duda kang halimaw ang customer, pindutin ang Wala po at hulaan kung anong nilalang siya.\n\nKapag tao pala siya, bababa ang reputasyon mo.",
                TextEn = "If you suspect a monster, press Refuse and guess what it is.\n\nIf it was a human, your reputation drops."
            },
            ["flashlight"] = new Tip
            {
                TitleFil = "Flashlight", TitleEn = "Flashlight",
                TextFil = "Kunin ang flashlight, tapos pindutin ulit para ilawan ang customer. Bantayan ang kanyang mga mata: may mga nilalang na kumikinang sa dilim.\n\nAng isang baterya ay 2 gamit. Bumili bago ang gabi.",
                TextEn = "Pick up the flashlight, then click again to shine it on the customer. Watch their eyes: some creatures glow in the dark.\n\nOne battery is 2 uses. Buy more before a night."
            },
            ["mirror"] = new Tip
            {
                TitleFil = "Salamin", TitleEn = "Mirror",
                TextFil = "Kunin ang salamin, tapos pindutin ulit. Haharap ka palayo para makita ang customer sa salamin.\n\nKung walang repleksyon, hindi siya tao.",
                TextEn = "Pick up the mirror, then click again. You turn around to watch the customer in the glass.\n\nIf there is no reflection, they are not human."
            },
            ["garlic"] = new Tip
            {
                TitleFil = "Bawang", TitleEn = "Garlic",
                TextFil = "Kunin ang bawang, tapos iabot sa customer. May mga nilalang na uurong o manginginig.\n\nBumili ng bawang bago ang gabi; ang matitira ay dadalhin sa susunod.",
                TextEn = "Pick up the garlic, then hold it out to the customer. Some creatures will recoil or shudder.\n\nBuy more garlic before a night; leftovers carry over."
            },
            ["salt"] = new Tip
            {
                TitleFil = "Asin", TitleEn = "Salt",
                TextFil = "Kunin ang asin, tapos ibuwal sa harap ng customer. May mga nilalang na iiwas o masasaktan.\n\nBumili ng asin bago ang gabi; ang matitira ay dadalhin sa susunod.",
                TextEn = "Pick up the salt, then shake it toward the customer. Some creatures will flinch away.\n\nBuy more salt before a night; leftovers carry over."
            },
            ["money"] = new Tip
            {
                TitleFil = "Pagsuri ng Pera", TitleEn = "Checking Money",
                TextFil = "Kunin ang lente at suriin ang perang ibinayad. Ang luma o kakaibang barya ay maaaring palatandaan ng isang nilalang.",
                TextEn = "Pick up the lens and look closely at the money they paid with. An old or strange coin can give a creature away."
            },
            ["shadow"] = new Tip
            {
                TitleFil = "Bumbilya", TitleEn = "Bulb Cord",
                TextFil = "Hilahin ang tali ng bumbilya para pumitik ang ilaw. Tingnan ang anino ng customer: meron ba? Tama ba ang hugis?",
                TextEn = "Pull the bulb cord to flicker the light. Look at the customer's shadow: is there one? Is its shape right?"
            },
            ["diary"] = new Tip
            {
                TitleFil = "Journal ni Lola", TitleEn = "Lola's Journal",
                TextFil = "Nandito ang lahat ng halimaw at ang kanilang mga palatandaan. Basahin mo kailan mo gusto; hindi humihinto o nauubusan ng oras habang nagbabasa.",
                TextEn = "Every monster and its warning signs are written here. Read it whenever you like; customers do not leave while you read."
            },
            ["lifelost"] = new Tip
            {
                TitleFil = "Nawalan ka ng buhay!", TitleEn = "You lost a life!",
                TextFil = "Halimaw pala ang nabentahan mo, kaya nawala ang isang puso. Kapag naubos ang puso, tapos ang laro.\n\nBago magbenta, gamitin ang mga kagamitan at basahin ang Journal ni Lola para makilala ang mga palatandaan.",
                TextEn = "That customer was a monster, so one heart is gone. When the hearts run out, the game is over.\n\nBefore selling, use your tools and read Lola's Journal to spot the warning signs."
            },
            ["shirt"] = new Tip
            {
                TitleFil = "Baliktad na Damit", TitleEn = "Inside-Out Shirt",
                TextFil = "May mga nilalang na umaalis lang kapag ginamit mo ang kanilang panlaban, tulad ng pagbaliktad ng damit para sa Tikbalang. Gamitin lang kapag duda ka.",
                TextEn = "Some creatures leave only when you use their counter, like turning your shirt inside out against a Tikbalang. Use it only when you suspect one."
            },
        };

        private static TutorialPopup popup;

        public static bool IsOpen => popup != null && popup.IsOpen;

        /// <summary>
        /// If this tip has not been seen yet (and it is Night 1), shows it, runs `proceed` after OK, and
        /// returns true: the caller must stop. Otherwise returns false and the caller carries on.
        /// </summary>
        public static bool Intercept(string id, Action proceed)
        {
            if (!Application.isPlaying || IsOpen || !Tips.ContainsKey(id) || PlayerPrefs.GetInt("tut_" + id, 0) == 1) return false;
            var spawner = UnityEngine.Object.FindFirstObjectByType<CustomerSpawner>();
            if (spawner == null || spawner.Night == null || spawner.Night.nightNo != 1 || spawner.Current == null) return false;   // only with a customer at the grille

            PlayerPrefs.SetInt("tut_" + id, 1);
            if (popup == null) popup = TutorialPopup.Create();
            Tip tip = Tips[id];
            bool fil = UiText.CurrentLanguage == UiText.Filipino;
            popup.Show(fil ? tip.TitleFil : tip.TitleEn, fil ? tip.TextFil : tip.TextEn, fil ? "Sige" : "OK", proceed);
            return true;
        }

        /// <summary>Shows a tip right now, once (any night). Nothing happens if it was already shown.</summary>
        public static void ShowNow(string id)
        {
            if (!Application.isPlaying || IsOpen || !Tips.ContainsKey(id) || PlayerPrefs.GetInt("tut_" + id, 0) == 1) return;
            PlayerPrefs.SetInt("tut_" + id, 1);
            if (popup == null) popup = TutorialPopup.Create();
            Tip tip = Tips[id];
            bool fil = UiText.CurrentLanguage == UiText.Filipino;
            popup.Show(fil ? tip.TitleFil : tip.TitleEn, fil ? tip.TextFil : tip.TextEn, fil ? "Sige" : "OK", null);
        }

        /// <summary>
        /// Shows a tip once, after the screen has calmed down (for example after a jumpscare ends). Any night.
        /// </summary>
        public static void ShowWhenQuiet(string id)
        {
            if (!Application.isPlaying || !Tips.ContainsKey(id) || PlayerPrefs.GetInt("tut_" + id, 0) == 1) return;
            PlayerPrefs.SetInt("tut_" + id, 1);
            if (popup == null) popup = TutorialPopup.Create();
            Tip tip = Tips[id];
            bool fil = UiText.CurrentLanguage == UiText.Filipino;
            popup.ShowAfterScare(fil ? tip.TitleFil : tip.TitleEn, fil ? tip.TextFil : tip.TextEn, fil ? "Sige" : "OK");
        }

        /// <summary>Counts these tips as already explained (the Night 1 walkthrough covers them).</summary>
        public static void MarkSeen(params string[] ids)
        {
            foreach (string id in ids) PlayerPrefs.SetInt("tut_" + id, 1);
        }

        /// <summary>A new game shows every tip (and the walkthrough) again.</summary>
        public static void ResetAll()
        {
            NightGuide.Reset();
            foreach (string id in Tips.Keys) PlayerPrefs.DeleteKey("tut_" + id);
        }
    }

    /// <summary>The pop-up window itself, built in code when first needed.</summary>
    public class TutorialPopup : MonoBehaviour
    {
        private GameObject root;
        private TMP_Text title, body, buttonLabel;
        private Action onClose;

        public bool IsOpen => root != null && root.activeSelf;

        public static TutorialPopup Create()
        {
            var go = new GameObject("TutorialPopup");
            var popup = go.AddComponent<TutorialPopup>();
            popup.Build();
            return popup;
        }

        public void Show(string titleText, string bodyText, string okText, Action proceed)
        {
            title.text = titleText; body.text = bodyText; buttonLabel.text = okText;
            onClose = proceed;
            root.SetActive(true);
        }

        public void ShowAfterScare(string titleText, string bodyText, string okText)
        {
            StartCoroutine(WaitThenShow(titleText, bodyText, okText));
        }

        private System.Collections.IEnumerator WaitThenShow(string titleText, string bodyText, string okText)
        {
            yield return new WaitForSeconds(0.6f);                       // let the jumpscare begin
            while (Tindahan.Customers.ScareEffects.IsPlaying) yield return null;
            yield return new WaitForSeconds(0.8f);                       // and settle
            Show(titleText, bodyText, okText, null);
        }

        private void Close()
        {
            root.SetActive(false);
            Action next = onClose;
            onClose = null;
            next?.Invoke();   // now the action the player originally pressed goes ahead
        }

        private void Build()
        {
            root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;   // above the game screens, below the old-tape filter
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Sprite wood = Resources.Load<Sprite>("UI/Button_Wood");
            Sprite green = Resources.Load<Sprite>("UI/Button_Serve");

            // Dim everything behind (and catch clicks so nothing underneath is pressed).
            Image dim = Panel("Dim", root.transform, 0f, 0f, 1f, 1f);
            dim.color = new Color(0f, 0f, 0f, 0.65f);

            Image panel = Panel("Panel", root.transform, 0.24f, 0.2f, 0.76f, 0.8f);
            panel.sprite = wood; panel.type = Image.Type.Sliced;
            panel.color = wood != null ? new Color(0.55f, 0.5f, 0.45f, 1f) : new Color(0.18f, 0.1f, 0.05f, 1f);

            title = Text("Title", panel.transform, 0.06f, 0.78f, 0.94f, 0.94f, 56, FontStyles.Bold, TextAlignmentOptions.Center);
            title.color = new Color(1f, 0.85f, 0.45f);
            body = Text("Body", panel.transform, 0.07f, 0.22f, 0.93f, 0.76f, 38, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            body.color = new Color(1f, 0.94f, 0.8f);

            Image button = Panel("OkButton", panel.transform, 0.32f, 0.05f, 0.68f, 0.19f);
            button.sprite = green; button.type = Image.Type.Sliced;
            button.color = green != null ? Color.white : new Color(0.2f, 0.45f, 0.2f, 1f);
            button.raycastTarget = true;
            var b = button.gameObject.AddComponent<Button>();
            b.onClick.AddListener(Close);
            buttonLabel = Text("Label", button.transform, 0f, 0f, 1f, 1f, 46, FontStyles.Bold, TextAlignmentOptions.Center);
            buttonLabel.color = new Color(1f, 0.95f, 0.8f);

            root.SetActive(false);
        }

        private static Image Panel(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go.GetComponent<Image>();
        }

        private static TMP_Text Text(string name, Transform parent, float x0, float y0, float x1, float y1, float size, FontStyles style, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.fontSize = size; t.fontStyle = style; t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }
    }
}
