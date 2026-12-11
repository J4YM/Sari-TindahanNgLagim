using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.Customers
{
    /// <summary>
    /// Eyes that only show in the flashlight beam: glowing red eyes (Kapre) or eyeshine like a cat's
    /// (Aswang). When the beam hits a monster the eyes light up and the monster lunges for a split second.
    /// </summary>
    public class FlashlightEyesTell : TellEffect
    {
        private GameObject eyes;
        private bool lunging;

        public override void ApplyPassive(int subtlety)
        {
            eyes = new GameObject("TellEyes");
            eyes.transform.SetParent(Customer.transform, false);

            // Glowing eyes are red, the eyeshine tell is pale green-blue.
            Color color = Tell.name.Contains("Glowing") ? new Color(1f, 0.1f, 0.05f) : new Color(0.55f, 1f, 0.85f);
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Collider col = eye.GetComponent<Collider>();
                if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
                eye.name = side < 0 ? "EyeL" : "EyeR";
                eye.transform.SetParent(eyes.transform, false);
                eye.transform.localScale = Vector3.one * 0.07f;
                Renderer r = eye.GetComponent<Renderer>();
                RendererTint.SetColor(r, color);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // A tiny light so the eyes really seem to glow.
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(eyes.transform, false);
            glow.type = LightType.Point;
            glow.color = color; glow.range = 0.9f; glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
            eyes.SetActive(false); // dark until the beam hits the face
        }

        // Eyes are visible only while the flashlight is on a customer whose tell was found.
        private void Update()
        {
            if (eyes == null) return;
            bool show = Revealed && ToolHand.BeamOn;
            if (eyes.activeSelf != show)
            {
                if (show) PlaceEyes();
                eyes.SetActive(show);
            }
        }

        // Put the eyes on the face, on the side facing Berto (the camera).
        private void PlaceEyes()
        {
            Vector3 head = Customer.HeadPosition();
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 toCam = cam.transform.position - head; toCam.y = 0f; toCam.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, toCam);   // sideways from Berto's view
            float forward = 0.16f;
            eyes.transform.SetPositionAndRotation(head + toCam * forward, Quaternion.identity);
            eyes.transform.GetChild(0).position = head + toCam * forward - right * 0.09f;
            eyes.transform.GetChild(1).position = head + toCam * forward + right * 0.09f;
        }

        protected override void OnRevealed()
        {
            if (!lunging) StartCoroutine(Lunge());
            ScareEffects.PlayFlinch();
        }

        // The split-second scare: the monster swells toward Berto, then settles back.
        private IEnumerator Lunge()
        {
            lunging = true;
            Transform t = Customer.transform;
            Vector3 normal = t.localScale;
            for (float x = 0f; x < 0.08f; x += Time.deltaTime)
            {
                t.localScale = normal * Mathf.Lerp(1f, 1.22f, x / 0.08f);
                yield return null;
            }
            for (float x = 0f; x < 0.3f; x += Time.deltaTime)
            {
                t.localScale = normal * Mathf.Lerp(1.22f, 1f, x / 0.3f);
                yield return null;
            }
            t.localScale = normal;
            lunging = false;
        }
    }
}
