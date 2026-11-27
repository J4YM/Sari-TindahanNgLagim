using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Imported models come in any size with the pivot anywhere (the character .glb files are 1 m tall
    /// with the pivot in the middle). Fit() wraps a model in a root object, scales it to a real height
    /// in meters and puts its feet on the root's origin, so every character stands correctly.
    /// </summary>
    public static class ModelFitter
    {
        /// <summary>Returns a new root whose child is a copy of the model, heightMeters tall, feet at the origin.</summary>
        public static GameObject Fit(GameObject modelPrefab, string rootName, float heightMeters, float floatHeight = 0f)
        {
            var root = new GameObject(rootName);
            GameObject model = Object.Instantiate(modelPrefab, root.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return root;

            // Combined bounds of all renderers, in world space (the root is at the origin with no rotation here).
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            if (b.size.y < 0.0001f) return root;

            float scale = heightMeters / b.size.y;
            model.transform.localScale = Vector3.one * scale;
            // After scaling about the origin, bottom is at b.min.y * scale and centre x/z at b.center * scale.
            model.transform.localPosition = new Vector3(-b.center.x * scale, -b.min.y * scale + floatHeight, -b.center.z * scale);
            return root;
        }

        /// <summary>
        /// Extra height off the floor. Kids stand on tiptoe (or on a stone) to reach the window, so their
        /// face shows in the pass-through opening. Their feet are hidden behind the counter wall anyway.
        /// </summary>
        public static float LiftFor(Tindahan.Data.AgeGroup age) =>
            age == Tindahan.Data.AgeGroup.Child ? 0.2f : 0f;

        /// <summary>Standing height for a human of this age group.</summary>
        public static float HeightFor(Tindahan.Data.AgeGroup age)
        {
            switch (age)
            {
                case Tindahan.Data.AgeGroup.Child: return 1.2f;
                case Tindahan.Data.AgeGroup.Teen: return 1.6f;
                case Tindahan.Data.AgeGroup.Elder: return 1.5f;
                default: return 1.7f;
            }
        }
    }
}
