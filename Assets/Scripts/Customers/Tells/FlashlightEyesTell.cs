using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.Customers
{
    /// <summary>
    /// Eyes that only show in the flashlight beam: glowing eyes (Kapre) or eyes that show an
    /// upside-down reflection (Aswang). Placeholder: two small spheres that appear when revealed.
    /// </summary>
    public class FlashlightEyesTell : TellEffect
    {
        private GameObject eyes;

        public override void ApplyPassive(int subtlety)
        {
            eyes = new GameObject("TellEyes");
            eyes.transform.SetParent(Customer.transform, false);

            // Glowing eyes are red, the reflection tell is pale blue.
            Color color = Tell.name.Contains("Glowing") ? new Color(1f, 0.15f, 0.1f) : new Color(0.6f, 0.8f, 1f);
            foreach (float x in new[] { -0.15f, 0.15f })
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Collider col = eye.GetComponent<Collider>();
                if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
                eye.transform.SetParent(eyes.transform, false);
                eye.transform.localPosition = new Vector3(x, 1.65f, -0.42f);
                eye.transform.localScale = Vector3.one * 0.1f;
                Renderer r = eye.GetComponent<Renderer>();
                RendererTint.SetColor(r, color);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            eyes.SetActive(false); // hidden until the flashlight hits the face
        }

        protected override void OnRevealed()
        {
            if (eyes != null) eyes.SetActive(true);
        }
    }
}
