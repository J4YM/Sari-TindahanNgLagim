using TMPro;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// The small name under a tool on the tray. Follows the chosen language. If the translation cannot be
    /// found (it comes back empty or as the key itself), the plain fallback name is shown instead.
    /// </summary>
    public class ToolLabel : MonoBehaviour
    {
        [SerializeField] private string key;
        [SerializeField] private string fallback;

        private TMP_Text text;
        private float timer;

        private void OnEnable() { text = GetComponent<TMP_Text>(); Refresh(); }

        private void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.5f;   // cheap: twice a second also catches a language change
            Refresh();
        }

        private void Refresh()
        {
            if (text == null) return;
            string shown = string.IsNullOrEmpty(key) ? "" : UiText.Get(key).Replace("\n", " ");
            bool missing = string.IsNullOrEmpty(shown) || shown == key || shown.StartsWith("No translation");
            if (missing) shown = fallback;
            if (text.text != shown) text.text = shown;
        }
    }
}
