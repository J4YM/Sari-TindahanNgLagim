using System;
using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Customers
{
    public enum CustomerState { Waiting, AtRegister, Finished }

    /// <summary>
    /// A customer standing at the grille: who they are, what they want, how they pay, their patience,
    /// and the tell components that make them a monster (if they are one).
    /// Created by CustomerFactory.
    /// </summary>
    public class Customer : MonoBehaviour
    {
        public CustomerTemplateSO Template { get; private set; }
        public NightSO Night { get; private set; }
        public Order Order { get; private set; }
        public MoneyTray Tendered { get; private set; }

        public CustomerState State { get; set; } = CustomerState.Waiting;
        public float PatienceMax { get; private set; }
        public float PatienceLeft { get; private set; }

        /// <summary>Seconds since the night started when this customer arrived.</summary>
        public float ArrivedAtSec { get; set; }
        public int HintsUsed { get; set; }

        /// <summary>The mirror camera reads this. MirrorTell sets it to false.</summary>
        public bool ReflectionVisible { get; set; } = true;

        public bool IsMonster => Template.IsMonster;

        /// <summary>Tells the player has already revealed with a tool.</summary>
        public HashSet<TellSO> RevealedTells { get; } = new HashSet<TellSO>();

        /// <summary>The right counter (salt, garlic, inside-out shirt) was used on this creature.</summary>
        public bool CounterApplied { get; set; }

        /// <summary>Player said "Wala po" but the creature did not leave (needs its counter first).</summary>
        public bool RefusalPending { get; set; }

        /// <summary>The creature the player named (null = no guess) and whether it was right (null = no guess).</summary>
        public CreatureSO IdentifiedCreature { get; set; }
        public bool? IdCorrect { get; set; }

        /// <summary>Tools the player used on this customer (CUSTOMER_VISIT.tools_used).</summary>
        public IReadOnlyCollection<DetectTool> ToolsUsed => toolsUsed;

        public event Action<Customer> TimedOut;

        /// <summary>A scared child ran off. Raised once, a moment after arriving.</summary>
        public event Action<Customer> Fled;

        /// <summary>Seconds a scared child stays before running away.</summary>
        public const float ScaredStaySeconds = 1.5f;

        /// <summary>True for the child who looks at the player and runs away. Nothing can be done with this customer.</summary>
        public bool IsScared => Template.runsAwayScared;

        private float scaredTimer;

        private readonly List<ITellEffect> tells = new List<ITellEffect>();
        private readonly HashSet<DetectTool> toolsUsed = new HashSet<DetectTool>();

        public void Init(CustomerTemplateSO template, NightSO night, Order order, MoneyTray tendered)
        {
            Template = template;
            Night = night;
            Order = order;
            Tendered = tendered;
            PatienceMax = PatienceLeft = template.patienceSec;
        }

        public void AddTell(ITellEffect effect) => tells.Add(effect);

        private void Update()
        {
            // Patience only runs down while the customer is waiting at the grille, not while being served.
            if (State != CustomerState.Waiting) return;

            if (IsScared)
            {
                scaredTimer += Time.deltaTime;
                if (scaredTimer >= ScaredStaySeconds)
                {
                    State = CustomerState.Finished;
                    Fled?.Invoke(this);
                }
                return;   // a scared child has no patience to run out
            }

            PatienceLeft -= Time.deltaTime;
            if (PatienceLeft <= 0f)
            {
                PatienceLeft = 0f;
                State = CustomerState.Finished;
                TimedOut?.Invoke(this);
            }
        }

        /// <summary>Using a tool takes time, so it costs patience.</summary>
        public void DrainPatience(float seconds) =>
            PatienceLeft = Mathf.Max(0f, PatienceLeft - seconds);

        /// <summary>The player used a tool. Each tell decides for itself if it was revealed.</summary>
        public InspectionResult Inspect(DetectTool tool)
        {
            toolsUsed.Add(tool);
            var revealed = new List<TellSO>();
            foreach (ITellEffect tell in tells)
                if (tell.OnInspected(tool)) { revealed.Add(tell.Tell); RevealedTells.Add(tell.Tell); }
            return new InspectionResult(tool, true, revealed);
        }

        /// <summary>The scared child bolts away from the grille, then disappears.</summary>
        public void RunAway()
        {
            State = CustomerState.Finished;
            if (Application.isPlaying) StartCoroutine(Bolt()); else Destroy(gameObject);
        }

        private System.Collections.IEnumerator Bolt()
        {
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                transform.position += new Vector3(0f, 0f, 9f * Time.deltaTime);   // away from the grille
                yield return null;
            }
            Destroy(gameObject);
        }

        public void Leave(bool lostLife = false)
        {
            State = CustomerState.Finished;

            // Only a wrong service (a heart lost) gets the jumpscare: the monster walks away,
            // then drops its disguise. A correct refusal just ends the visit quietly.
            if (Application.isPlaying && IsMonster && lostLife)
            {
                StartCoroutine(JumpscareLeave(lostLife));
                return;
            }
            Destroy(gameObject);
        }

        /// <summary>Seconds the monster's true form lunges at the camera.</summary>
        private const float JumpscareSeconds = 0.9f;

        /// <summary>How long and how fast (m/s) the monster walks away before the jumpscare.</summary>
        private const float WalkAwaySeconds = 1.5f;
        private const float WalkAwaySpeed = 1.2f;

        /// <summary>
        /// Hides the human disguise, shows the true-form model (if the creature has one),
        /// plays the sting, lunges at the camera, then removes the customer.
        /// </summary>
        private System.Collections.IEnumerator JumpscareLeave(bool lostLife)
        {
            CreatureSO creature = Template.creature;
            Camera cam = Camera.main;

            // 1) The customer turns around and walks away from the grille, as if nothing happened.
            Vector3 awayDir = Vector3.forward;
            if (cam != null)
            {
                awayDir = transform.position - cam.transform.position;
                awayDir.y = 0f;
                awayDir.Normalize();
            }
            transform.rotation = Quaternion.LookRotation(awayDir, Vector3.up);   // back to the player
            for (float t = 0f; t < WalkAwaySeconds; t += Time.deltaTime)
            {
                transform.position += awayDir * (WalkAwaySpeed * Time.deltaTime);
                yield return null;
            }

            // 2) Only now the disguise drops: hide the human body.
            foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;

            // The lost heart hits the player: red flash, shake, Berto falls to the floor.
            ScareEffects.PlayLifeLost();

            // Show the true form where the customer stood.
            GameObject monster = null;
            if (creature != null && creature.model != null)
            {
                monster = ModelFitter.Fit(creature.model, "TrueForm_" + creature.creatureName,
                                          creature.modelHeight, creature.modelFloatHeight);
                monster.transform.position = transform.position;
                if (cam != null)
                {
                    // Face the player.
                    Vector3 look = cam.transform.position - monster.transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.001f) monster.transform.rotation = Quaternion.LookRotation(look);
                }
            }

            // Sound: a temporary 2D source so it is loud and not cut off when this customer is destroyed.
            if (creature != null && creature.jumpscareSound != null)
            {
                var sfx = new GameObject("JumpscareSound");
                AudioSource src = sfx.AddComponent<AudioSource>();
                src.spatialBlend = 0f;
                src.clip = creature.jumpscareSound;
                src.Play();
                Destroy(sfx, creature.jumpscareSound.length + 0.1f);
            }

            // Lunge toward the camera and grow.
            if (monster != null && cam != null)
            {
                Vector3 start = monster.transform.position;
                Vector3 end = Vector3.Lerp(start, cam.transform.position, 0.7f);
                Vector3 baseScale = monster.transform.localScale;
                for (float t = 0f; t < JumpscareSeconds; t += Time.deltaTime)
                {
                    float k = t / JumpscareSeconds;
                    monster.transform.position = Vector3.Lerp(start, end, k * k);   // speeds up
                    monster.transform.localScale = baseScale * (1f + k * 0.5f);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(JumpscareSeconds);
            }

            if (monster != null) Destroy(monster);
            Destroy(gameObject);
        }
    }
}
