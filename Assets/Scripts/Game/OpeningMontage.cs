using System.Collections;
using Tindahan.Customers;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Moving pictures behind the opening dialog: a few slow camera glides through the tindahan, inside and
    /// outside, one after another like a film montage. It films the real store of the Game scene with its own
    /// camera into a picture placed behind the words. Destroyed when the dialog ends.
    /// </summary>
    public class OpeningMontage : MonoBehaviour
    {
        private const float ShotSeconds = 7f;
        private const float FadeSeconds = 0.9f;
        private const float Brightness = 0.7f;   // dimmed so the words stay easy to read

        // One glide: the camera moves from -> to while its aim moves lookFrom -> lookTo. Positions are in
        // the store's own space: the grille window is at z 0.65, the back wall at z -2.45.
        private struct Shot { public Vector3 From, To, LookFrom, LookTo; }

        private static readonly Shot[] Shots =
        {
            // outside: coming up to the store from the road
            new Shot { From = new Vector3(1.5f, 3.2f, 9f),    To = new Vector3(0.3f, 2.1f, 5.5f),  LookFrom = new Vector3(0f, 1.8f, 0f),   LookTo = new Vector3(0f, 1.6f, 0f) },
            // inside: across the shelves
            new Shot { From = new Vector3(-2.2f, 1.7f, 0.1f), To = new Vector3(1.6f, 1.6f, 0.1f),  LookFrom = new Vector3(-2f, 1.3f, -2.4f), LookTo = new Vector3(1.5f, 1.3f, -2.4f) },
            // outside: past the window from the side
            new Shot { From = new Vector3(-4.2f, 1.8f, 4f),   To = new Vector3(-1.2f, 1.7f, 3.4f), LookFrom = new Vector3(-0.5f, 1.5f, 0.6f), LookTo = new Vector3(0.3f, 1.5f, 0.6f) },
            // inside: from the corner toward the counter
            new Shot { From = new Vector3(-2.8f, 1.9f, -2f),  To = new Vector3(-1.4f, 1.7f, -1.8f), LookFrom = new Vector3(1.5f, 1.1f, 0.2f), LookTo = new Vector3(0.6f, 1.2f, 0.6f) },
            // inside: toward the grille, where the customers will stand
            new Shot { From = new Vector3(1f, 1.8f, -1.6f),   To = new Vector3(0f, 1.6f, -0.5f),   LookFrom = new Vector3(0f, 1.4f, 0.7f),  LookTo = new Vector3(0f, 1.45f, 0.7f) },
        };

        private Camera cam;
        private RenderTexture frames;
        private RawImage picture;
        private GameObject tray;   // Berto's tool shelf floats in front of the player camera: hidden for the film

        /// <summary>Starts the montage on a new picture placed just above `background`, behind everything else.</summary>
        public static OpeningMontage Play(Image background)
        {
            var go = new GameObject("OpeningMontage", typeof(RectTransform), typeof(RawImage));
            var rect = (RectTransform)go.transform;
            rect.SetParent(background.transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var montage = go.AddComponent<OpeningMontage>();
            montage.Begin();
            return montage;
        }

        private void Begin()
        {
            picture = GetComponent<RawImage>();
            picture.raycastTarget = false;
            picture.color = Color.black;

            frames = new RenderTexture(Mathf.Min(Screen.width, 1280), Mathf.Min(Screen.height, 720), 24);
            var camObject = new GameObject("MontageCamera");
            cam = camObject.AddComponent<Camera>();
            if (Camera.main != null) cam.CopyFrom(Camera.main);
            cam.targetTexture = frames;
            cam.fieldOfView = 55f;
            cam.depth = -10f;
            picture.texture = frames;

            ToolPickup pickup = Object.FindFirstObjectByType<ToolPickup>();
            if (pickup != null) { tray = pickup.transform.parent.gameObject; tray.SetActive(false); }

            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            for (int i = 0; ; i = (i + 1) % Shots.Length)
            {
                Shot shot = Shots[i];
                for (float t = 0f; t < ShotSeconds; t += Time.unscaledDeltaTime)
                {
                    float k = t / ShotSeconds;
                    cam.transform.position = Vector3.Lerp(shot.From, shot.To, k);
                    cam.transform.LookAt(Vector3.Lerp(shot.LookFrom, shot.LookTo, k));
                    // fade up from black at the start of a shot, down to black at its end
                    float light = Mathf.Clamp01(Mathf.Min(t, ShotSeconds - t) / FadeSeconds) * Brightness;
                    picture.color = new Color(light, light, light, 1f);
                    yield return null;
                }
            }
        }

        private void OnDestroy()
        {
            if (cam != null) Destroy(cam.gameObject);
            if (frames != null) { frames.Release(); Destroy(frames); }
            if (tray != null) tray.SetActive(true);
        }
    }
}
