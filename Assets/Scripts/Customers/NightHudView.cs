using System.Collections.Generic;
using System.Text;
using TMPro;
using Tindahan.Data;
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
            tools.ToolUsed += OnToolUsed;
            decisions.VisitFinished += OnVisitFinished;
            decisions.MonsterAttacked += OnMonsterAttacked;
            decisions.BestiaryUnlocked += OnBestiaryUnlocked;
            decisions.GameOver += OnGameOver;
            if (endText != null) endText.text = "";
        }

        private void OnDisable()
        {
            spawner.CustomerArrived -= OnCustomerArrived;
            spawner.NightFinished -= OnNightFinished;
            tools.ToolUsed -= OnToolUsed;
            decisions.VisitFinished -= OnVisitFinished;
            decisions.MonsterAttacked -= OnMonsterAttacked;
            decisions.BestiaryUnlocked -= OnBestiaryUnlocked;
            decisions.GameOver -= OnGameOver;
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
            statusText.text = $"Buhay / Lives: {s.Lives}    Reputasyon: {s.Reputation}    Pera: {Money.Format(s.CashCentavos)}"
                              + $"    Customer {spawner.Arrived}/{spawner.Total}";

            suppliesText.text = $"Baterya {tools.FlashlightBattery}   Bawang {tools.GarlicStock}   Asin {tools.SaltStock}";

            Customer c = spawner.Current;
            customerText.text = c == null
                ? "..."
                : $"{c.Template.displayName}\nPasensya / Patience: {Mathf.CeilToInt(c.PatienceLeft)}s";
        }

        // ---- event handlers: each adds a line to the log ----

        private void OnCustomerArrived(Customer c)
        {
            log.Clear();
            AddLine($"Dumating: {c.Template.displayName}");
            RefreshStatus();
        }

        private void OnToolUsed(InspectionResult r)
        {
            if (!r.WasUsed) { AddLine($"{r.Tool}: wala nang supply / out of supply"); return; }

            if (!r.FoundSomething) { AddLine($"{r.Tool}: walang kakaiba / nothing unusual"); return; }
            foreach (TellSO tell in r.Revealed)
                AddLine($"<color=#ff8080>{r.Tool}: {tell.description}</color>");
        }

        private void OnVisitFinished(VisitRecord v)
        {
            string what = v.WasAnomaly ? "monster" : "tao / human";
            AddLine($"{v.Decision} ({what})");
        }

        private void OnMonsterAttacked(CreatureSO creature) =>
            AddLine($"<color=#ff4040>ATAKE! {creature.creatureName} - nawalan ka ng buhay / you lost a life</color>");

        private void OnBestiaryUnlocked(CreatureSO creature) =>
            AddLine($"<color=#80ff80>Bestiary: {creature.creatureName}</color>");

        private void OnNightFinished()
        {
            NightState s = decisions.State;
            endText.text = $"TAPOS ANG GABI / NIGHT OVER\nPera {Money.Format(s.CashCentavos)}  "
                           + $"Nahuli {s.AnomaliesCaught}  Naibenta sa monster {s.AnomaliesServed}  Tinanggihang tao {s.HumansRefused}";
        }

        private void OnGameOver() =>
            endText.text = "GAME OVER\nNawalan ka ng lahat ng buhay / You ran out of lives";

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
