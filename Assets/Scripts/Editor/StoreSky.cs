using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// The night sky seen through the grille window: a very dark blue sky, a pale moon with a soft
    /// glow, and a scatter of stars. Everything is unlit (lights do not touch it) and made of
    /// a few cheap objects, so phones handle it. Called by StoreBuilder.
    /// To move the moon, change MoonDirection; to change the star count, change StarCount.
    /// </summary>
    public static class StoreSky
    {
        private static readonly Vector3 MoonDirection = new Vector3(-0.35f, 0.30f, 1f);   // left of the window, a bit up
        private const float MoonDistance = 70f;
        private const float MoonSize = 6f;
        private const int StarCount = 220;

        public static void Build(Transform store, Camera cam)
        {
            // Dark blue background instead of the default grey-green.
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.015f, 0.04f);
            cam.farClipPlane = 300f;

            var sky = new GameObject("NightSky").transform;
            sky.SetParent(store, false);
            Vector3 origin = new Vector3(0f, 1.5f, 0f);   // roughly where the player's eyes are

            Material moonMat = UnlitMaterial("Sky_Moon", new Color(0.93f, 0.95f, 1f, 1f), false);
            Material haloMat = UnlitMaterial("Sky_MoonHalo", new Color(0.55f, 0.65f, 0.9f, 0.10f), true);
            Material starMat = UnlitMaterial("Sky_Star", new Color(0.9f, 0.93f, 1f, 1f), false);

            Vector3 dir = MoonDirection.normalized;
            Sphere(sky, "Moon", origin + dir * MoonDistance, MoonSize, moonMat);
            Sphere(sky, "MoonHalo", origin + dir * (MoonDistance + 1f), MoonSize * 2.6f, haloMat);

            // Stars: tiny quads, all turned to face the player, merged into ONE mesh (one draw call).
            var rng = new System.Random(7);
            var verts = new Vector3[StarCount * 4];
            var tris = new int[StarCount * 6];
            for (int i = 0; i < StarCount; i++)
            {
                // A random direction above the horizon, away from the moon so it is not drowned in its glow.
                Vector3 d;
                do
                {
                    d = new Vector3((float)rng.NextDouble() * 2f - 1f, 0.08f + (float)rng.NextDouble() * 0.92f, (float)rng.NextDouble() * 2f - 1f).normalized;
                } while (Vector3.Angle(d, dir) < 9f);

                float size = 0.10f + (float)rng.NextDouble() * 0.22f;
                Vector3 center = origin + d * 90f;
                Vector3 right = Vector3.Cross(Vector3.up, d).normalized * size;
                Vector3 up = Vector3.Cross(d, right).normalized * size;
                int v = i * 4;
                verts[v] = center - right - up; verts[v + 1] = center + right - up;
                verts[v + 2] = center + right + up; verts[v + 3] = center - right + up;
                int t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            var mesh = new Mesh { name = "Sky_Stars", vertices = verts, triangles = tris };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, "Assets/Art/Materials/Sky_Stars.asset");   // overwritten on each build

            var stars = new GameObject("Stars", typeof(MeshFilter), typeof(MeshRenderer));
            stars.transform.SetParent(sky, false);
            stars.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = stars.GetComponent<MeshRenderer>();
            r.sharedMaterial = starMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void Sphere(Transform parent, string name, Vector3 pos, float size, Material mat)
        {
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = name;
            Object.DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(parent, false);
            s.transform.position = pos;
            s.transform.localScale = Vector3.one * size;
            var r = s.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // A material that ignores lights: it always shows its own colour.
        private static Material UnlitMaterial(string name, Color color, bool transparent)
        {
            string path = "Assets/Art/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            mat.SetColor("_BaseColor", color);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
