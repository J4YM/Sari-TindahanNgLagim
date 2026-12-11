using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// A little life for a standing customer, done in code (the models have no skeleton):
    /// slow breathing and a gentle side-to-side sway around the feet.
    /// Disable it before moving or turning the customer yourself.
    /// </summary>
    public class CustomerIdle : MonoBehaviour
    {
        [SerializeField] private float swayDegrees = 1.2f;
        [SerializeField] private float breathAmount = 0.008f;   // 0.008 = 0.8% taller on the in-breath

        private Quaternion baseRotation;
        private Vector3 baseScale;
        private float offset;

        private void Start()
        {
            baseRotation = transform.rotation;
            baseScale = transform.localScale;
            offset = Random.value * 10f;   // so two customers never move in step
        }

        private void Update()
        {
            float t = Time.time + offset;
            transform.rotation = baseRotation * Quaternion.Euler(0f, Mathf.Sin(t * 0.5f) * 2f, Mathf.Sin(t * 0.9f) * swayDegrees);
            float breath = Mathf.Sin(t * 2f) * breathAmount;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f, 1f + breath, 1f));
        }
    }
}
