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
            decisions.BestiaryUnlocked += OnBestiaryUnlocked;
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
            decisions.BestiaryUnlocked -= OnBestiaryUnlocked;
            decisions.GameOver -= OnGameOver;
            decisions.Identified -= OnIdentified;
            decisions.CreatureLeftAngry -= OnLeftAngry;
            decisions.CreatureStays -= OnCreatureStays;
            if (hints != null) { hints.HintGiven -= OnHint; hints.OutOfHints -= OnOutOfHints; }
            if (counters != null) counters.CounterApplied -= OnCounter;
        }

        // Refresh the numbers a few times a second (cheaper than every frame, good for phones).
        private void Update()
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.2f;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            NightState s = decisions.State;
            statusText.text = UiText.Get(K.HudStatus, s.Lives, s.Reputation, Money.Format(s.CashCentavos),
                                         spawner.Arrived, spawner.Total);
            suppliesText.text = UiText.Get(K.HudSupplies, tools.FlashlightBattery, tools.GarlicStock, tools.SaltStock);

            Customer c = spawner.Current;
            customerText.text = c == null
                ? "..."
                : UiText.Get(K.HudCustomer, c.Template.displayName, Mathf.CeilToInt(c.PatienceLeft));
        }

        // ---- event handlers: each adds a line to the log, in the current language ----

        private void OnCustomerArrived(Customer c)
        {
            log.Clear();
            AddLine(UiText.Get(K.LogArrived, c.Template.displayName));
            RefreshStatus();
        }

        private void OnToolUsed(InspectionResult r)
        {
            string tool = BestiaryText.ToolLabel(r.Tool);
            if (!r.WasUsed) { AddLine(UiText.Get(K.LogToolNoSupply, tool)); return; }
            if (!r.FoundSomething) { AddLine(UiText.Get(K.LogToolNothing, tool)); return; }

            foreach (TellSO tell in r.Revealed)
                AddLine("<color=#ff8080>" + UiText.Get(K.LogToolFound, tool, tell.description) + "</color>");
        }

        private void OnVisitFinished(VisitRecord v) => AddLine(UiText.Get(VisitKey(v)));

        // Which log text describes how a visit ended.
        private static string VisitKey(VisitRecord v)
        {
            switch (v.Decision)
            {
                case Decision.Served: return v.WasAnomaly ? K.LogServedMonster : K.LogServedHuman;
                case Decision.Refused: return v.WasAnomaly ? K.LogRefusedMonster : K.LogRefusedHuman;
                case Decision.Fled: return K.LogKidFled;
                default: return v.WasAnomaly ? K.LogTimedOutMonster : K.LogTimedOutHuman;
            }
        }

        private void OnMonsterAttacked(CreatureSO creature) =>
            AddLine("<color=#ff4040>" + UiText.Get(K.LogAttack, creature.creatureName) + "</color>");

        private void OnBestiaryUnlocked(CreatureSO creature) =>
            AddLine("<color=#80ff80>" + UiText.Get(K.LogBestiary, creature.creatureName) + "</color>");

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
