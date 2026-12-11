using System.Collections.Generic;
using TMPro;
using Tindahan.Game;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Bestiary
{
    /// <summary>
    /// The bestiary screen: a list of the nine creatures on the left, the selected one's page on the right.
    /// Read-only. It reads the player's unlocks from the save each time it opens, so a creature unlocked
    /// a moment ago shows up. Used from the main menu and from the pause screen in the Game scene.
    /// </summary>
    public class BestiaryScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform listContainer;
        [SerializeField, Tooltip("An inactive Button used as the pattern for each creature in the list.")]
        private Button buttonTemplate;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TMP_Text progressText;

        public bool IsOpen => panel.activeSelf;

        private readonly List<GameObject> listItems = new List<GameObject>();

        public void Open()
        {
            GameManager gm = GameManager.Instance;
            List<BestiaryEntry> entries = BestiaryBuilder.Build(
                gm.Database.creatures, gm.Service.GetBestiaryUnlocks(gm.Player.player_id));

            // Lola Sari's journal is complete from the start, so the player knows what to look out for.
            // The save still records which creatures were caught, for "times caught".
            entries = entries.ConvertAll(e => new BestiaryEntry(e.Creature, true, e.TimesCaught));

            RebuildList(entries);
            progressText.text = "";
            if (entries.Count > 0) Show(entries[0]);

            panel.SetActive(true);
        }

        public void Close() => panel.SetActive(false);

        private void RebuildList(List<BestiaryEntry> entries)
        {
            foreach (GameObject item in listItems)
            {
                item.SetActive(false);   // Destroy only happens at the end of the frame
                Destroy(item);
            }
            listItems.Clear();

            foreach (BestiaryEntry entry in entries)
            {
                Button b = Instantiate(buttonTemplate, listContainer);
                b.gameObject.SetActive(true);
                b.GetComponentInChildren<TMP_Text>().text = BestiaryText.ListLabel(entry);

                BestiaryEntry picked = entry; // copy for the lambda
                b.onClick.AddListener(() => Show(picked));
                listItems.Add(b.gameObject);
            }
        }

        private void Show(BestiaryEntry entry) => detailText.text = BestiaryText.Describe(entry);
    }
}
