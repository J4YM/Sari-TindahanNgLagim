using System;
using System.Collections.Generic;
using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Runs a night's queue: plans the customers (NightPlanner), spawns one at a time at the grille,
    /// and brings the next one after the previous customer leaves.
    /// </summary>
    public class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private ContentDatabase database;
        [SerializeField, Min(1)] private int nightNo = 1;
        [SerializeField] private Transform spawnPoint;
        [SerializeField, Min(0f), Tooltip("Seconds of quiet between one customer leaving and the next arriving.")]
        private float delayBetweenCustomers = 2.5f;
        [SerializeField] private bool startOnPlay = true;

        /// <summary>The customer at the grille now, or null between customers.</summary>
        public Customer Current { get; private set; }
        public NightSO Night { get; private set; }
        public ContentDatabase Database => database;
        public int Arrived { get; private set; }
        public int Total { get; private set; }
        public float NightElapsedSec { get; private set; }

        public event Action<Customer> CustomerArrived;
        public event Action NightFinished;
        public event Action NightStarted;

        private readonly Queue<CustomerTemplateSO> queue = new Queue<CustomerTemplateSO>();
        private HashSet<TellSO> taught;
        private System.Random rng;
        private float nextSpawnTimer;
        private Customer leaving;   // still walking away or jumpscaring; the next one waits for it
        private bool running;
        // Which monsters have visited lately (kept across nights while the game is open), so all kinds get a turn.
        private static readonly HashSet<CustomerTemplateSO> seenMonsters = new HashSet<CustomerTemplateSO>();

        private void Start()
        {
            if (startOnPlay) StartNight(nightNo);
        }

        public void StartNight(int number)
        {
            NightSO night = database.nights.Find(n => n != null && n.nightNo == number);
            if (night == null)
            {
                Debug.LogError("CustomerSpawner: no NightSO with nightNo " + number + ". Run Tindahan > Generate Seed Data.");
                return;
            }
            StartNight(night);
        }

        /// <summary>Starts a night from its asset. Endless Night uses this to repeat the hardest night.</summary>
        public void StartNight(NightSO night)
        {
            Night = night;

            rng = new System.Random();
            taught = NightPlanner.KnowableTells(database, Night.nightNo);
            queue.Clear();
            foreach (CustomerTemplateSO t in NightPlanner.Plan(Night, database, taught, rng, seenMonsters)) queue.Enqueue(t);

            Total = queue.Count;
            Arrived = 0;
            NightElapsedSec = 0f;
            nextSpawnTimer = 1f; // short pause before the first customer
            running = true;
            NightStarted?.Invoke();
        }

        /// <summary>Stops the night (game over). Removes the customer at the grille.</summary>
        public void StopNight()
        {
            running = false;
            queue.Clear();
            if (Current != null) Destroy(Current.gameObject);
            Current = null;
            leaving = null;
        }

        /// <summary>DecisionController calls this after a customer has left.</summary>
        public void NotifyCustomerGone()
        {
            leaving = Current;
            Current = null;
            nextSpawnTimer = delayBetweenCustomers;
            // While playing, Update ends the night once the last customer is gone. Tests have no Update.
            if (!Application.isPlaying) FinishIfEmpty();
        }

        private void FinishIfEmpty()
        {
            if (!running || queue.Count > 0) return;
            running = false;
            NightFinished?.Invoke();
        }

        private void Update()
        {
            if (!running) return;
            NightElapsedSec += Time.deltaTime;

            // A destroyed object compares equal to null, so this waits for the last one to be fully gone.
            if (Current != null || leaving != null) return;
            if (queue.Count == 0)
            {
                if (Arrived > 0) FinishIfEmpty();
                return;
            }
            nextSpawnTimer -= Time.deltaTime;
            if (nextSpawnTimer > 0f) return;

            SpawnNext();
        }

        // A monster can wear anyone's face. This copies the monster's template and gives it the look of a random
        // customer, so the way somebody looks never says whether they are human.
        private CustomerTemplateSO Disguise(CustomerTemplateSO monster)
        {
            var looks = new List<ArchetypeSO>();
            foreach (CustomerTemplateSO t in database.customerTemplates)
                if (t != null && !t.IsMonster && !t.runsAwayScared && t.archetype != null) looks.Add(t.archetype);
            if (looks.Count == 0) return monster;

            CustomerTemplateSO copy = Instantiate(monster);   // same id, so saving still works
            copy.name = monster.name;
            copy.archetype = looks[rng.Next(looks.Count)];
            return copy;
        }

        private void SpawnNext()
        {
            CustomerTemplateSO template = queue.Dequeue();
            if (template.IsMonster) template = Disguise(template);
            Vector3 position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            Quaternion? facing = spawnPoint != null ? spawnPoint.rotation : (Quaternion?)null;
            Customer customer = CustomerFactory.Create(template, Night, database, taught, rng, position, facing);

            if (customer == null)
            {
                // The factory already logged why. Count it as arrived and move on so the night cannot get stuck.
                Arrived++;
                nextSpawnTimer = 0f;
                if (queue.Count == 0) { running = false; NightFinished?.Invoke(); }
                return;
            }

            Arrived++;
            customer.ArrivedAtSec = NightElapsedSec;
            Current = customer;
            customer.WalkIn();   // only runs while playing: SpawnNext is called from Update
            CustomerArrived?.Invoke(customer);
        }
    }
}
