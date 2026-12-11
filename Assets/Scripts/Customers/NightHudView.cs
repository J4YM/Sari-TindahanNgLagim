using System.Collections.Generic;
using System.Text;
using TMPro;
using Tindahan.Data;
using Tindahan.Bestiary;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Plain on-screen readout for a night: lives, reputation, cash, the customer, patience,
    /// what the tools found, and the outcome of each visit. Contains no game rules, it only displays.
    /// </summary>
    public class NightHudView : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private DecisionController decisions;
        [SerializeField] private InspectionTools tools;
        [SerializeField, Tooltip("Optional: shows hints.")] private KutobHintService hints;
        [SerializeField, Tooltip("Optional: shows counters.")] private CounterController counters;

        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text customerText;
        [SerializeField] private TMP_Text suppliesText;
        [SerializeField] private TMP_Text logText;
        [SerializeField] private TMP_Text endText;
        [SerializeField, Min(1)] private int maxLogLines = 9;

        private readonly List<string> log = new List<string>();
        private float refreshTimer;

        private void OnEnable()
        {
            spawner.CustomerArrived += OnCustomerArrived;
            spawner.NightFinished += OnNightFinished;
            spawner.NightStarted += OnNightStarted;
            tools.ToolUsed += OnToolUsed;
            decisions.VisitFinished += OnVisitFinished;
            decisions.MonsterAttacked += OnMonsterAttacked;
            decisions.GameOver += OnGameOver;
            decisions.Identified += OnIdentified;
            decisions.CreatureLeftAngry += OnLeftAngry;
            decisions.CreatureStays += OnCreatureStays;
            if (hints != null) { hints.HintGiven += OnHint; hints.OutOfHints += OnOutOfHints; }
            if (counters != null) counters.CounterApplied += OnCounter;
            if (endText != null) endText.text = "";
        }

        private void OnDisable()
        {
            spawner.CustomerArrived -= OnCustomerArrived;
            spawner.NightFinished -= OnNightFinished;
            spawner.NightStarted -= OnNightStarted;
            tools.ToolUsed -= OnToolUsed;
            decisions.VisitFinished -= OnVisitFinished;
            decisions.MonsterAttacked -= OnMonsterAttacked;
            decisions.GameOver -= OnGameOver;
            decisions.Identified -= OnIdentified;
            decisions.CreatureLeftAngry -= OnLeftAngry;
            decisions.CreatureStays -= OnCreatureStays;
            if (hints != null) { hints.HintGiven -= OnHint; hints.OutOfHints -= OnOutOfHints; }
            if (counters != null) counters.CounterApplied -= OnCounter;
        }

        // Refresh the numbers a few times a second (cheaper than every frame, good for phones).
        // ---- the night clock (10 PM to 5 AM) ----
        private float clockHour = -1f;

        // The clock follows the customers: each one is an equal slice of the night, so it can never run out while
        // somebody is still waiting. It creeps forward during a visit and reaches closing time after the last one.
        private void TickClock()
        {
            NightSO night = spawner.Night;
            if (night == null) return;
            if (spawner.Arrived == 0) { clockHour = night.startHour; return; }
            float slice = (night.endHour - night.startHour) / Mathf.Max(1, spawner.Total);
            bool visiting = spawner.Current != null;
            float target = night.startHour + slice * (spawner.Arrived - (visiting ? 0.1f : 0f));
            // Slow while time passes normally, quicker when it has fallen far behind.
            float speed = target - clockHour > slice * 0.6f ? slice / 3f : slice / 30f;
            clockHour = Mathf.MoveTowards(clockHour, target, speed * Time.deltaTime);
        }

        private string ClockText()
        {
            float hour = clockHour < 0f ? 22f : clockHour;
            int minutes = Mathf.FloorToInt(hour * 60f / 5f) * 5;          // shown in steps of five minutes
            int h24 = (minutes / 60) % 24;
            int h12 = h24 % 12 == 0 ? 12 : h24 % 12;
            return h12 + ":" + (minutes % 60).ToString("00") + (h24 < 12 ? " AM" : " PM");
        }

        private void Update()
        {
            TickClock();
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.2f;
            RefreshStatus();
        }

        [SerializeField, Tooltip("The row of hearts that shows the lives.")] private HeartsView hearts;

        private void RefreshStatus()
        {
            NightState s = decisions.State;
            statusText.text = UiText.Get(K.HudStatus, s.Lives, s.Reputation, Money.Format(s.CashCentavos),
                                         spawner.Arrived, spawner.Total);
            // The lives are shown as hearts, so cut the "Lives: n" part off the front of the line.
            int cut = statusText.text.IndexOf("    ");
            if (cut >= 0) statusText.text = statusText.text.Substring(cut).TrimStart();
            // The customer count at the end is replaced by the time of night.
            int last = statusText.text.LastIndexOf("    ");
            if (last >= 0) statusText.text = statusText.text.Substring(0, last) + "    " + ClockText();
            if (hearts != null) hearts.SetLives(s.Lives);
            suppliesText.text = UiText.Get(K.HudSupplies, 0, tools.GarlicStock, tools.SaltStock);
            int gap = suppliesText.text.IndexOf("   ");   // the flashlight is unlimited now, so drop the battery part
            if (gap >= 0) suppliesText.text = suppliesText.text.Substring(gap).TrimStart();

            // The customer's description (like "Huge man in the dark") used to be shown here for testing.
            // It gave away who is a monster, so the line is hidden for the real game.
            if (customerText != null) customerText.gameObject.SetActive(false);
        }

        // ---- event handlers: each adds a line to the log, in the current language ----

        private void OnCustomerArrived(Customer c)
        {
            log.Clear();   // (no "Arrived: ..." line: the description gave the monsters away)
            RefreshStatus();
        }

        private void OnToolUsed(InspectionResult r)
        {
            string tool = BestiaryText.ToolLabel(r.Tool);
            if (!r.WasUsed) { AddLine(UiText.Get(K.LogToolNoSupply, tool)); return; }

            // What the player noticed is told in the typed box at the bottom of the screen (see Narrator),
            // so a clue that has no animation of its own is still explained.
            if (r.Revealed.Count == 0)
            {
                Tindahan.Game.Narrator.Say(UiText.CurrentLanguage == UiText.Filipino
                    ? "Wala kang napansing kakaiba."
                    : "You notice nothing unusual.");
                return;
            }
            var lines = new System.Collections.Generic.List<string>();
            foreach (TellSO tell in r.Revealed) lines.Add(tell.description);
            Tindahan.Game.Narrator.Say(string.Join(" ", lines));
        }

        private void OnVisitFinished(VisitRecord v)
        {
            string key = VisitKey(v);
            if (key != null) AddLine(UiText.Get(key));   // null = say nothing (the jumpscare already tells the player)
        }

        // Which log text describes how a visit ended.
        private static string VisitKey(VisitRecord v)
        {
            switch (v.Decision)
            {
                case Decision.Served: return v.WasAnomaly ? null : K.LogServedHuman;   // selling to a monster: the jumpscare says it all
                case Decision.Refused: return v.WasAnomaly ? K.LogRefusedMonster : K.LogRefusedHuman;
                case Decision.Fled: return K.LogKidFled;
                default: return v.WasAnomaly ? null : K.LogTimedOutHuman;
            }
        }

        private void OnMonsterAttacked(CreatureSO creature) =>
            AddLine("<color=#ff4040>" + UiText.Get(K.LogAttack, creature.creatureName) + "</color>");


        private void OnNightStarted()
        {
            log.Clear();
            if (logText != null) logText.text = "";
            if (endText != null) endText.text = "";
        }

        private void OnNightFinished()
        {
            NightState s = decisions.State;
            endText.text = UiText.Get(K.HudNightOver, Money.Format(s.CashCentavos),
                                      s.AnomaliesCaught, s.AnomaliesServed, s.HumansRefused);
        }

        private void OnIdentified(CreatureSO creature, int bonus) =>
            AddLine("<color=#80ff80>" + UiText.Get(K.LogIdentified, creature.creatureName, Money.Format(bonus)) + "</color>");

        private void OnLeftAngry(CreatureSO creature) =>
            AddLine("<color=#ffb060>" + UiText.Get(K.LogAngry, creature.creatureName) + "</color>");

        private void OnCreatureStays(CreatureSO creature) =>
            AddLine("<color=#ff4040>" + UiText.Get(K.LogStays) + "</color>");

        private void OnCounter(CreatureSO creature) =>
            AddLine("<color=#80ff80>" + UiText.Get(K.LogCounterWorked) + "</color>");

        private void OnHint(string text, DetectTool tool) =>
            AddLine("<color=#80c0ff>" + UiText.Get(K.LogHint, hints.Remaining, text) + "</color>");

        private void OnOutOfHints() => AddLine(UiText.Get(K.LogNoHints));

        private void OnGameOver() => endText.text = UiText.Get(K.HudGameOver);

        private void AddLine(string line)
        {
            log.Add(line);
            if (log.Count > maxLogLines) log.RemoveAt(0);

            var sb = new StringBuilder();
            foreach (string l in log) sb.AppendLine(l);
            logText.text = sb.ToString();
        }
    }
}
