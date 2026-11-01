using System.Collections;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Flinches when salt (Manananggal) or garlic (Mangkukulam) is put on the counter.
    /// Placeholder animation: the customer shakes for half a second.
    /// </summary>
    public class CounterFlinchTell : TellEffect
    {
        protected override void OnRevealed()
        {
            if (Application.isPlaying) StartCoroutine(Shake());
        }

        private IEnumerator Shake()
        {
            Vector3 home = Customer.transform.position;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                Customer.transform.position = home + new Vector3(Random.Range(-0.08f, 0.08f), 0f, 0f);
                yield return null;
            }
            Customer.transform.position = home;
        }
    }
}
