using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Shows a 3D model inside a UI picture: a small hidden "stage" far below the store, with its own
    /// camera and a red light, drawn into a texture that a RawImage displays. Used in the last scene,
    /// where the Bakunawa slowly appears as Berto changes. The camera's background is set to the scene's
    /// background colour, so only the model seems to appear.
    /// </summary>
    public class RevealStage
    {
        private static readonly Vector3 StagePosition = new Vector3(0f, -500f, 0f);   // far out of sight
        private const float ModelLength = 4f;    // metres along its longest side
        private const float SwayDegrees = 18f;   // how far it turns left and right

        private readonly GameObject root;
        private readonly Transform pivot;         // the model turns around this, at its centre
        private float time;
        private readonly Camera cam;
        private readonly RenderTexture frames;
        private readonly RawImage image;

        public RevealStage(GameObject modelPrefab, RawImage target)
        {
            image = target;
            root = new GameObject("RevealStage");
            root.transform.position = StagePosition;

            // The model, scaled so its longest side is ModelLength and centred on the stage.
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            Transform model = Object.Instantiate(modelPrefab, pivot).transform;
            Bounds b = Measure(model);
            float scale = ModelLength / Mathf.Max(b.size.x, b.size.y, b.size.z);
            model.localScale *= scale;
            b = Measure(model);
            model.position += StagePosition - b.center;

            var lightObject = new GameObject("RevealLight");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(1.5f, 2f, -3f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 10f;
            light.intensity = 3f;
            light.color = new Color(1f, 0.35f, 0.25f);   // a red glow

            RectTransform rect = target.rectTransform;
            Vector2 size = rect.rect.size;
            frames = new RenderTexture(Mathf.Max(64, (int)size.x), Mathf.Max(64, (int)size.y), 24);
            var camObject = new GameObject("RevealCamera");
            camObject.transform.SetParent(root.transform, false);
            cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.targetTexture = frames;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;                      // the store, far above, is never drawn
            cam.fieldOfView = 40f;
            camObject.transform.localPosition = new Vector3(0f, 0.4f, -ModelLength * 1.6f);
            camObject.transform.LookAt(StagePosition);

            image.texture = frames;
            SetVisibility(0f, Color.black);
            image.gameObject.SetActive(true);
        }

        /// <param name="amount">0 = hidden, 1 = fully visible.</param>
        public void SetVisibility(float amount, Color background)
        {
            cam.backgroundColor = background;
            image.color = new Color(1f, 1f, 1f, amount);
        }

        /// <summary>Slowly sways the body left and right. Call every frame.</summary>
        public void Turn(float seconds)
        {
            time += seconds;
            pivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 0.35f) * SwayDegrees, 0f);
        }

        public void Destroy()
        {
            image.gameObject.SetActive(false);
            image.texture = null;
            Object.Destroy(root);
            frames.Release();
            Object.Destroy(frames);
        }

        private static Bounds Measure(Transform t)
        {
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
