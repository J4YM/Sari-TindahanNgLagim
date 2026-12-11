using System;
using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Game;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Customers
{
    public enum CustomerState { Waiting, AtRegister, Finished, Revealing, Arriving }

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

        /// <summary>Walks in facing away from the window (a tell).</summary>
        /// <summary>Set to true to bring back the old rule where a customer leaves when their patience runs out.</summary>
        public static bool TimeLimitEnabled = false;

        public bool WalksBackward { get; set; }
        /// <summary>No footstep sound while walking (a tell; hooves make their own sound).</summary>
        public bool NoShoeSound { get; set; }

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

            // A scared child now waits at the grille like anyone else (it no longer bolts after a moment).

            if (!TimeLimitEnabled) return;   // customers wait as long as the player needs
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
        /// <summary>World position of the face (about 92% of the way up the body). Used to aim lights and mirrors.</summary>
        public Vector3 HeadPosition()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return transform.position + Vector3.up * 1.6f;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return new Vector3(b.center.x, b.min.y + b.size.y * 0.92f, b.center.z);
        }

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
            StopIdle();
            State = CustomerState.Finished;
            if (Application.isPlaying) StartCoroutine(Bolt()); else Destroy(gameObject);
        }

        private System.Collections.IEnumerator Bolt()
        {
            // The child sprints off to the left or the right.
            yield return WalkTo(transform.position + Vector3.right * (RandomSide() * SideDistance), running: true);
            Destroy(gameObject);
        }

        // Stop the breathing and swaying before the customer walks or runs off.
        private void StopIdle()
        {
            var idle = GetComponent<CustomerIdle>();
            if (idle != null) idle.enabled = false;
        }

        /// <summary>Walking speed in m/s, and how far to the side customers come from and go to.</summary>
        private const float WalkSpeed = 1.6f;
        private const float RunSpeed = 4f;
        private const float SideDistance = 2.8f;   // out of sight behind the wall beside the window

        /// <summary>
        /// Starts the customer off to one side and walks them to the window. Until they get there they are
        /// "Arriving": no patience runs and no button works on them.
        /// </summary>
        public void WalkIn()
        {
            State = CustomerState.Arriving;
            StartCoroutine(Arrive());
        }

        private System.Collections.IEnumerator Arrive()
        {
            Vector3 spot = transform.position;
            Quaternion facing = transform.rotation;
            transform.position = spot + Vector3.right * (RandomSide() * SideDistance);
            yield return WalkTo(spot);
            transform.rotation = facing;                 // turn to the player
            gameObject.AddComponent<CustomerIdle>();     // breathe and sway while waiting
            State = CustomerState.Waiting;
        }

        // Walk off to the left or the right, then disappear.
        private System.Collections.IEnumerator WalkAside()
        {
            yield return WalkTo(transform.position + Vector3.right * (RandomSide() * SideDistance));
            Destroy(gameObject);
        }

        private static float RandomSide() => UnityEngine.Random.value < 0.5f ? -1f : 1f;

        // Moves in a straight line, facing the way it goes, with a step bounce and footsteps.
        // Running is faster, bounces higher and leans forward.
        private System.Collections.IEnumerator WalkTo(Vector3 target, bool running = false)
        {
            Vector3 start = transform.position;
            Vector3 path = target - start;
            float seconds = path.magnitude / (running ? RunSpeed : WalkSpeed);
            if (seconds <= 0f) yield break;

            float stepRate = running ? 13f : 7f;
            float bounceHeight = running ? 0.12f : 0.035f;
            transform.rotation = Quaternion.LookRotation(path.normalized, Vector3.up)
                                 * Quaternion.Euler(running ? 14f : 0f, WalksBackward ? 180f : 0f, 0f);

            if (GameSounds.Instance != null && !NoShoeSound) GameSounds.Instance.StartSteps(running);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float bounce = Mathf.Abs(Mathf.Sin(t * stepRate)) * bounceHeight;
                transform.position = Vector3.Lerp(start, target, t / seconds) + Vector3.up * bounce;
                yield return null;
            }
            transform.position = target;
            if (GameSounds.Instance != null) GameSounds.Instance.StopSteps();
        }

        public void Leave(bool lostLife = false)
        {
            StopIdle();
            State = CustomerState.Finished;

            // Only a wrong service (a heart lost) gets the jumpscare: the monster walks away,
            // then drops its disguise. A correct refusal just ends the visit quietly.
            if (Application.isPlaying && IsMonster && lostLife)
            {
                StartCoroutine(JumpscareLeave(lostLife));
                return;
            }
            if (Application.isPlaying) StartCoroutine(WalkAside()); else Destroy(gameObject);
        }

        /// <summary>Seconds the monster's true form lunges at the camera.</summary>
        private const float JumpscareSeconds = 1.1f;

        /// <summary>How long and how fast (m/s) the monster walks away before the jumpscare.</summary>

        /// <summary>
        /// Hides the human disguise, shows the true-form model (if the creature has one),
        /// plays the sting, lunges at the camera, then removes the customer.
        /// </summary>
        private System.Collections.IEnumerator JumpscareLeave(bool lostLife)
        {
            CreatureSO creature = Template.creature;
            Camera cam = Camera.main;

            // 1) No warning: the disguise drops at once, right where the customer stands.
            // 2) Hide the human body.
            foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;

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

            // The scream starts the very moment the face appears.
            if (GameSounds.Instance != null) GameSounds.Instance.PlayScream(true);
            if (creature != null && creature.jumpscareSound != null)
            {
                // A temporary 2D source so it is loud and not cut off when this customer is destroyed.
                var sfx = new GameObject("JumpscareSound");
                AudioSource src = sfx.AddComponent<AudioSource>();
                src.spatialBlend = 0f;
                src.clip = creature.jumpscareSound;
                SoundChannel.Attach(src, SoundGroup.Jumpscare);
                src.Play();
                Destroy(sfx, Mathf.Min(creature.jumpscareSound.length + 0.1f, JumpscareSeconds + 0.4f));   // never carries over to the next customer
            }

            // Rush the FACE into the camera. The model is shifted so its head is at Berto's eye height,
            // and it stops about half a meter away so the face fills the screen (not the coat).
            if (monster != null && cam != null)
            {
                Renderer[] parts = monster.GetComponentsInChildren<Renderer>();
                Bounds bounds = parts[0].bounds;
                foreach (Renderer r in parts) bounds.Encapsulate(r.bounds);
                float headY = bounds.min.y + bounds.size.y * 0.93f;
                float lift = cam.transform.position.y - headY;   // how far to move it so the face is at eye level

                Vector3 toMonster = monster.transform.position - cam.transform.position;
                toMonster.y = 0f;
                Vector3 dir = toMonster.normalized;
                Vector3 far = monster.transform.position;
                Vector3 start = cam.transform.position + dir * Mathf.Max(1.4f, toMonster.magnitude * 0.45f);
                start.y = far.y + lift;
                Vector3 end = cam.transform.position + dir * (0.5f + 0.08f * bounds.size.y);
                end.y = far.y + lift;
                Vector3 baseScale = monster.transform.localScale;

                // A pale light just in front of the face, so it can be seen in the dark store.
                var lightGO = new GameObject("FaceLight");
                lightGO.transform.SetParent(monster.transform, true);
                var faceLight = lightGO.AddComponent<Light>();
                faceLight.type = LightType.Point;
                faceLight.color = new Color(0.85f, 0.9f, 1f);
                faceLight.range = 3f;
                faceLight.shadows = LightShadows.None;

                bool impact = false;
                const float rush = 0.2f;
                for (float t = 0f; t < JumpscareSeconds; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / rush);
                    Vector3 pos = Vector3.Lerp(start, end, k * k * k);   // explosive speed-up
                    if (t > rush) pos += UnityEngine.Random.insideUnitSphere * 0.02f;   // trembling in your face
                    monster.transform.position = pos - new Vector3(0f, 0f, 0f);
                    monster.transform.localScale = baseScale * (1f + k * 0.2f);
                    lightGO.transform.position = cam.transform.position + dir * 0.3f + Vector3.up * 0.1f;
                    // The light strobes after impact, like a failing bulb.
                    faceLight.intensity = t < rush ? 2f : (UnityEngine.Random.value < 0.35f ? 0.3f : 4f);

                    if (!impact && t >= rush)
                    {
                        impact = true;
                        ScareEffects.PlayLifeLost(silent: true);   // the shake and the flash happen on impact
                    }
                    yield return null;
                }
            }
            else
            {
                ScareEffects.PlayLifeLost(silent: true);
                yield return new WaitForSeconds(JumpscareSeconds);
            }

            if (monster != null) Destroy(monster);
            Destroy(gameObject);
        }
    }
}
