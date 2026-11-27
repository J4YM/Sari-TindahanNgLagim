using TMPro;
using Tindahan.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Customers
{
    /// <summary>
    /// The "Kilalanin" panel (a small bestiary). When the player refuses on Night 3 or later, this opens
    /// with one button per creature plus "Hindi ko alam" (skip). DecisionController records which creature
    /// was named (identified_creature_id) and whether it was right (id_correct), and pays the bonus.
    /// Put this script on an object that stays active, and assign the panel it shows and hides.
    /// </summary>
    public class IdentifyPanel : MonoBehaviour
    {
        [SerializeField] private DecisionController decisions;
        [SerializeField] private ContentDatabase database;
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform buttonContainer;
        [SerializeField, Tooltip("An inactive Button used as the pattern for each creature button.")]
        private Button buttonTemplate;

        private bool built;

        /// <summary>Shows the panel. Called by DecisionController.RequestRefuse.</summary>
        public void Open()
        {
            if (!built) BuildButtons();
            panel.SetActive(true);
        }

        /// <summary>"Hindi ko alam" button: refuse without naming anyone.</summary>
        public void Skip()
        {
            panel.SetActive(false);
            decisions.RefuseWithGuess(null);
        }

        /// <summary>"Bumalik" button: close without deciding anything.</summary>
        public void Cancel() => panel.SetActive(false);

        private void Pick(CreatureSO creature)
        {
            panel.SetActive(false);
            decisions.RefuseWithGuess(creature);
        }

        // One button per creature, made once from the template button.
        private void BuildButtons()
        {
            built = true;
            foreach (CreatureSO creature in database.creatures)
            {
                if (creature == null) continue;
                Button b = Instantiate(buttonTemplate, buttonContainer);
                b.gameObject.SetActive(true);
                b.GetComponentInChildren<TMP_Text>().text = creature.creatureName;

                CreatureSO picked = creature; // copy for the lambda
                b.onClick.AddListener(() => Pick(picked));
            }
        }
    }
}
