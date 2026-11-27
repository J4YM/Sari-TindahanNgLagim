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
        private float delayBetweenCustomers = 2f;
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
        private bool running;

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
            taught = NightPlanner.TaughtTells(database, Night.nightNo);
            queue.Clear();
            foreach (CustomerTemplateSO t in NightPlanner.Plan(Night, database, taught, rng)) queue.Enqueue(t);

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
        }

        /// <summary>DecisionController calls this after a customer has left.</summary>
        public void NotifyCustomerGone()
        {
            Current = null;
            nextSpawnTimer = delayBetweenCustomers;
            if (running && queue.Count == 0)
            {
                running = false;
                NightFinished?.Invoke();
            }
        }

        private void Update()
        {
            if (!running) return;
            NightElapsedSec += Time.deltaTime;

            if (Current != null || queue.Count == 0) return;
            nextSpawnTimer -= Time.deltaTime;
            if (nextSpawnTimer > 0f) return;

            SpawnNext();
        }

        private void SpawnNext()
        {
            CustomerTemplateSO template = queue.Dequeue();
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
            CustomerArrived?.Invoke(customer);
        }
    }
}
